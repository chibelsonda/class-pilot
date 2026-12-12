using System.Net;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.SchedulingJobs.Services;
using ClassPilot.Api.Features.SchedulingJobs.Worker;
using ClassPilot.Api.Features.SchedulingReadiness.Responses;
using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingReadiness.Services;

public sealed class SchedulingReadinessService(
    AppDbContext dbContext, TenantDbAccess tenant, SchedulingSnapshotBuilder snapshots)
{
    public async Task<IReadOnlyList<SchedulingReadinessResponse>> GetAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        var term = await dbContext.AcademicTerms.AsNoTracking().SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == academicTermUuid && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Academic term was not found in this school.", HttpStatusCode.NotFound);
        var problem = await snapshots.BuildAsync(schoolId, term, 0, 15_000, cancellationToken);
        var results = await EvaluateAsync(term, problem, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return results;
    }

    internal async Task RequireReadyAsync(AcademicTerm term, SchedulingProblem problem, CancellationToken cancellationToken)
    {
        var errors = (await EvaluateAsync(term, problem, cancellationToken)).Count(item => item.Severity == "error");
        if (errors > 0)
            throw new AppException($"Resolve {errors} scheduling readiness error(s) and try again.");
    }

    private async Task<IReadOnlyList<SchedulingReadinessResponse>> EvaluateAsync(
        AcademicTerm term, SchedulingProblem problem, CancellationToken cancellationToken)
    {
        var results = new List<SchedulingReadinessResponse>();
        if (!await dbContext.ScheduleShifts.AnyAsync(shift => shift.SchoolId == term.SchoolId
            && shift.AcademicTermId == term.Id && shift.IsActive && shift.ArchivedAt == null, cancellationToken))
            results.Add(new("no_shifts", "error", "academic_term", term.Uuid, "Add at least one active schedule shift."));
        if (problem.TimeSlots.Count == 0)
            results.Add(new("no_instructional_slots", "error", "academic_term", term.Uuid, "Add instructional time slots to an active shift."));
        if (problem.Assignments.Count == 0)
            results.Add(new("no_assignments", "error", "academic_term", term.Uuid, "Add at least one teaching assignment."));
        if (problem.Rooms.Count == 0)
            results.Add(new("no_rooms", "error", "academic_term", term.Uuid, "Add at least one active room."));

        var unassignedSections = await dbContext.Sections.AsNoTracking()
            .Where(section => section.SchoolId == term.SchoolId && section.SchoolYearId == term.SchoolYearId
                && section.IsActive && !dbContext.SectionShiftAssignments.Any(item =>
                    item.SchoolId == term.SchoolId && item.AcademicTermId == term.Id
                    && item.SectionId == section.Id && item.Shift.IsActive && item.Shift.ArchivedAt == null))
            .Select(section => new { section.Uuid, section.Name }).ToListAsync(cancellationToken);
        results.AddRange(unassignedSections.Select(section => new SchedulingReadinessResponse(
            "section_without_shift", "error", "section", section.Uuid, $"Assign section {section.Name} to an active schedule shift.")));

        var teachers = problem.Teachers.ToDictionary(teacher => teacher.Uuid);
        foreach (var group in problem.Assignments.GroupBy(assignment => assignment.TeacherUuid))
        {
            if (!teachers.TryGetValue(group.Key, out var teacher))
            {
                results.Add(new("teacher_inactive", "error", "teacher", group.Key, "Select an active teacher for these assignments."));
                continue;
            }
            if (teacher.Availability.Count == 0)
            {
                results.Add(new("teacher_without_availability", "error", "teacher", teacher.Uuid,
                    $"Add an available window for {teacher.DisplayName}."));
            }
            var minutes = group.Sum(assignment => assignment.MeetingsPerWeek * assignment.MeetingDurationMinutes);
            if (minutes > teacher.MaxWeeklyMinutes)
            {
                results.Add(new("teacher_weekly_overload", "error", "teacher", teacher.Uuid,
                    $"{teacher.DisplayName} has {minutes} assigned minutes, above the {teacher.MaxWeeklyMinutes}-minute weekly limit."));
            }
            foreach (var assignment in group)
            {
                var label = $"{assignment.SubjectName} for {assignment.SectionName}";
                if (!teacher.QualifiedSubjectUuids.Contains(assignment.SubjectUuid))
                {
                    results.Add(new("teacher_unqualified", "error", "teaching_assignment", assignment.Uuid,
                        $"{teacher.DisplayName} is not qualified to teach {assignment.SubjectName}."));
                }
                else if (teacher.Availability.Count > 0 && !HasPlacement(problem, assignment))
                {
                    results.Add(new("assignment_without_placement", "error", "teaching_assignment", assignment.Uuid,
                        $"{label} has no eligible placement. Check the class shift, period block, teacher availability, and room requirements."));
                }
            }
        }

        var instructionalMinutes = await dbContext.TeachingAssignments.AsNoTracking()
            .Where(assignment => assignment.SchoolId == term.SchoolId && assignment.AcademicTermId == term.Id
                && assignment.IsActive && assignment.ArchivedAt == null && assignment.RequiredInstructionalMinutes != null
                && assignment.RequiredInstructionalMinutes != assignment.MeetingsPerWeek * assignment.MeetingDurationMinutes)
            .Select(assignment => new
            {
                assignment.Uuid, assignment.Subject.Name, assignment.RequiredInstructionalMinutes,
                Total = assignment.MeetingsPerWeek * assignment.MeetingDurationMinutes
            }).ToListAsync(cancellationToken);
        results.AddRange(instructionalMinutes.Select(item => new SchedulingReadinessResponse(
            "instructional_minutes_mismatch", "warning", "teaching_assignment", item.Uuid,
            $"{item.Name} requires {item.RequiredInstructionalMinutes} minutes but its meeting pattern totals {item.Total} minutes.")));
        if (results.All(item => item.Severity != "error"))
        {
            try
            {
                problem.Validate();
            }
            catch (SchedulingContractException exception)
            {
                results.Add(new("invalid_snapshot", "error", "academic_term", term.Uuid, exception.Message));
            }
        }
        return results;
    }

    private static bool HasPlacement(SchedulingProblem problem, AssignmentSnapshot assignment)
    {
        try
        {
            assignment.Validate();
            return SchedulingCandidates.HasPlacement(problem, assignment);
        }
        catch (SchedulingContractException)
        {
            return false;
        }
    }
}
