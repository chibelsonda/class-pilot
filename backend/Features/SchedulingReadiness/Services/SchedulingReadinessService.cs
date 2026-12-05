using System.Net;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.SchedulingReadiness.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingReadiness.Services;

public sealed class SchedulingReadinessService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<IReadOnlyList<SchedulingReadinessResponse>> GetAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid academicTermUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var term = await dbContext.AcademicTerms.AsNoTracking()
            .Where(item => item.SchoolId == schoolId
                && item.Uuid == academicTermUuid
                && item.ArchivedAt == null)
            .Select(item => new { item.Id, item.SchoolYearId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Academic term was not found in this school.", HttpStatusCode.BadRequest);

        var results = new List<SchedulingReadinessResponse>();
        var shifts = await dbContext.ScheduleShifts.AsNoTracking()
            .Where(shift => shift.SchoolId == schoolId && shift.AcademicTermId == term.Id
                && shift.IsActive && shift.ArchivedAt == null)
            .ToListAsync(cancellationToken);
        if (shifts.Count == 0)
        {
            results.Add(new("no_shifts", "error", "academic_term", academicTermUuid,
                "Add at least one active schedule shift."));
        }

        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(slot => slot.SchoolId == schoolId && slot.AcademicTermId == term.Id
                && slot.SlotType == "instructional" && slot.IsActive && slot.ArchivedAt == null)
            .OrderBy(slot => slot.DayOfWeek)
            .ThenBy(slot => slot.StartsAtMinute)
            .ToListAsync(cancellationToken);
        if (slots.Count == 0)
        {
            results.Add(new("no_instructional_slots", "error", "academic_term", academicTermUuid,
                "Add instructional time slots to an active shift."));
        }

        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Include(assignment => assignment.Teacher)
            .Include(assignment => assignment.Subject)
            .Include(assignment => assignment.Section)
            .Include(assignment => assignment.LearningGroup)
            .Where(assignment => assignment.SchoolId == schoolId
                && assignment.AcademicTermId == term.Id
                && assignment.IsActive && assignment.ArchivedAt == null)
            .ToListAsync(cancellationToken);
        if (assignments.Count == 0)
        {
            results.Add(new("no_assignments", "error", "academic_term", academicTermUuid,
                "Add at least one teaching assignment."));
        }

        var sections = await dbContext.Sections.AsNoTracking()
            .Where(section => section.SchoolId == schoolId
                && section.SchoolYearId == term.SchoolYearId && section.IsActive)
            .ToListAsync(cancellationToken);
        var sectionShiftAssignments = await dbContext.SectionShiftAssignments.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id)
            .ToListAsync(cancellationToken);
        var assignedSectionIds = sectionShiftAssignments
            .Select(item => item.SectionId)
            .ToHashSet();
        foreach (var section in sections.Where(section => !assignedSectionIds.Contains(section.Id)))
        {
            results.Add(new(
                "section_without_shift",
                "error",
                "section",
                section.Uuid,
                $"Assign section {section.Name} to a schedule shift."));
        }

        var availability = await dbContext.TeacherAvailabilityWindows.AsNoTracking()
            .Where(window => window.SchoolId == schoolId && window.AcademicTermId == term.Id
                && window.ArchivedAt == null
                && (window.AvailabilityType == "available" || window.AvailabilityType == "preferred"))
            .Select(window => window.TeacherId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var availableTeacherIds = availability.ToHashSet();
        foreach (var teacher in assignments.Where(assignment => !availableTeacherIds.Contains(assignment.TeacherId))
            .Select(assignment => assignment.Teacher)
            .DistinctBy(teacher => teacher.Id))
        {
            results.Add(new(
                "teacher_without_availability",
                "error",
                "teacher",
                teacher.Uuid,
                $"Add an available window for {teacher.FirstName} {teacher.LastName}."));
        }

        var specializations = await dbContext.TeacherSpecializations.AsNoTracking()
            .Where(specialization => specialization.SchoolId == schoolId)
            .Select(specialization => new { specialization.TeacherId, specialization.SubjectId })
            .ToListAsync(cancellationToken);
        var qualifiedPairs = specializations
            .Select(item => (item.TeacherId, item.SubjectId))
            .ToHashSet();
        foreach (var assignment in assignments.Where(assignment =>
            !qualifiedPairs.Contains((assignment.TeacherId, assignment.SubjectId))))
        {
            results.Add(new(
                "teacher_unqualified",
                "error",
                "teaching_assignment",
                assignment.Uuid,
                $"{assignment.Teacher.FirstName} {assignment.Teacher.LastName} is not qualified to teach {assignment.Subject.Name}."));
        }

        foreach (var group in assignments.GroupBy(assignment => assignment.Teacher))
        {
            var assignedMinutes = group.Sum(assignment =>
                assignment.MeetingsPerWeek * assignment.MeetingDurationMinutes);
            if (assignedMinutes > group.Key.MaxWeeklyMinutes)
            {
                results.Add(new(
                    "teacher_weekly_overload",
                    "error",
                    "teacher",
                    group.Key.Uuid,
                    $"{group.Key.FirstName} {group.Key.LastName} has {assignedMinutes} assigned minutes, above the {group.Key.MaxWeeklyMinutes}-minute weekly limit."));
            }
        }

        foreach (var assignment in assignments)
        {
            if (!HasInstructionalBlock(slots, assignment))
            {
                var target = assignment.Section?.Name ?? assignment.LearningGroup?.Name ?? "the target";
                results.Add(new(
                    "duration_without_slot",
                    "error",
                    "teaching_assignment",
                    assignment.Uuid,
                    $"{assignment.Subject.Name} for {target} has no {assignment.ConsecutivePeriods}-period consecutive instructional block matching its {assignment.MeetingDurationMinutes}-minute duration."));
            }

            if (assignment.RequiredInstructionalMinutes.HasValue
                && assignment.RequiredInstructionalMinutes.Value
                    != assignment.MeetingsPerWeek * assignment.MeetingDurationMinutes)
            {
                results.Add(new(
                    "instructional_minutes_mismatch",
                    "warning",
                    "teaching_assignment",
                    assignment.Uuid,
                    $"{assignment.Subject.Name} requires {assignment.RequiredInstructionalMinutes.Value} minutes but its meeting pattern totals {assignment.MeetingsPerWeek * assignment.MeetingDurationMinutes} minutes."));
            }
        }

        var roomTypes = await dbContext.Rooms.AsNoTracking()
            .Where(room => room.SchoolId == schoolId && room.IsActive)
            .Select(room => room.RoomType.ToLower())
            .Distinct()
            .ToListAsync(cancellationToken);
        var roomTypeSet = roomTypes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var assignment in assignments.Where(assignment =>
            assignment.RequiredRoomType != null
            && !roomTypeSet.Contains(assignment.RequiredRoomType)))
        {
            results.Add(new(
                "missing_room_type",
                "error",
                "teaching_assignment",
                assignment.Uuid,
                $"No active room satisfies the required room type {assignment.RequiredRoomType}."));
        }

        return results;
    }

    private static bool HasInstructionalBlock(
        IReadOnlyCollection<ScheduleTimeSlot> slots,
        TeachingAssignment assignment)
    {
        var requiredPeriods = Math.Max(assignment.ConsecutivePeriods, (short)1);
        return slots
            .GroupBy(slot => new { slot.ShiftId, slot.DayOfWeek })
            .SelectMany(group => group.OrderBy(slot => slot.StartsAtMinute)
                .Select((_, index) => group.OrderBy(slot => slot.StartsAtMinute)
                    .Skip(index)
                    .Take(requiredPeriods)
                    .ToArray()))
            .Any(block => block.Length == requiredPeriods
                && block[0].StartsAtMinute == block.Min(slot => slot.StartsAtMinute)
                && block[^1].EndsAtMinute - block[0].StartsAtMinute
                    == assignment.MeetingDurationMinutes
                && block.Sum(slot => slot.EndsAtMinute - slot.StartsAtMinute)
                    == assignment.MeetingDurationMinutes
                && block.Zip(block.Skip(1), (first, second) =>
                    first.EndsAtMinute == second.StartsAtMinute).All(value => value));
    }
}
