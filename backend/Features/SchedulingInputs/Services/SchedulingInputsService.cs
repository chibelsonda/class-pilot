using System.Net;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Requests;
using ClassPilot.Api.Features.SchedulingInputs.Responses;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Subjects.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingInputs.Services;

public sealed class SchedulingInputsService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<IReadOnlyList<ScheduleShiftResponse>> ListShiftsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var term = await RequireTermAsync(schoolId, academicTermUuid, cancellationToken);
        var shifts = await dbContext.ScheduleShifts.AsNoTracking()
            .Where(shift => shift.SchoolId == schoolId && shift.AcademicTermId == term.Id
                && shift.ArchivedAt == null)
            .OrderBy(shift => shift.StartsAtMinute)
            .ThenBy(shift => shift.Name)
            .ToListAsync(cancellationToken);

        var shiftIds = shifts.Select(shift => shift.Id).ToArray();
        var sectionAssignments = await (
            from assignment in dbContext.SectionShiftAssignments.AsNoTracking()
            join section in dbContext.Sections.AsNoTracking()
                on new { assignment.SchoolId, assignment.SchoolYearId, SectionId = assignment.SectionId }
                equals new { section.SchoolId, section.SchoolYearId, SectionId = section.Id }
            where assignment.SchoolId == schoolId
                && assignment.AcademicTermId == term.Id
                && shiftIds.Contains(assignment.ShiftId)
                && section.IsActive
            orderby section.GradeLevel.GradeNumber, section.Name
            select new { assignment.ShiftId, Section = section })
            .ToListAsync(cancellationToken);

        var timeSlotCounts = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(slot => slot.SchoolId == schoolId && shiftIds.Contains(slot.ShiftId)
                && slot.ArchivedAt == null)
            .GroupBy(slot => slot.ShiftId)
            .Select(group => new { ShiftId = group.Key, Count = group.LongCount() })
            .ToDictionaryAsync(item => item.ShiftId, item => item.Count, cancellationToken);

        return shifts.Select(shift =>
        {
            var sections = sectionAssignments
                .Where(item => item.ShiftId == shift.Id)
                .Select(item => item.Section)
                .ToArray();
            return new ScheduleShiftResponse(
                shift.Uuid,
                schoolUuid,
                academicTermUuid,
                shift.Name,
                shift.Code,
                shift.StartsAtMinute,
                shift.EndsAtMinute,
                shift.IsActive,
                sections.Select(section => section.Uuid).ToArray(),
                sections.Select(section => section.Name).ToArray(),
                timeSlotCounts.GetValueOrDefault(shift.Id));
        }).ToArray();
    }

    public async Task<Guid> SaveShiftAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, Guid? shiftUuid,
        SaveScheduleShiftRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var term = await RequireTermAsync(schoolId, academicTermUuid, cancellationToken);
        var sectionUuids = request.SectionUuids.Distinct().ToArray();
        var sections = await dbContext.Sections
            .Where(section => section.SchoolId == schoolId
                && section.SchoolYearId == term.SchoolYearId
                && section.IsActive
                && sectionUuids.Contains(section.Uuid))
            .ToListAsync(cancellationToken);
        if (sections.Count != sectionUuids.Length)
        {
            throw new AppException("One or more sections were not found in this school year.");
        }

        var shift = shiftUuid.HasValue
            ? await dbContext.ScheduleShifts.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && item.Uuid == shiftUuid.Value && item.ArchivedAt == null, cancellationToken)
            : null;
        if (shiftUuid.HasValue && shift is null)
        {
            throw new AppException("Schedule shift was not found in this academic term.", HttpStatusCode.NotFound);
        }

        if (shift is not null)
        {
            var hasOutOfRangeSlot = await dbContext.ScheduleTimeSlots.AnyAsync(slot =>
                slot.ShiftId == shift.Id && slot.ArchivedAt == null
                && (slot.StartsAtMinute < request.StartsAtMinute
                    || slot.EndsAtMinute > request.EndsAtMinute), cancellationToken);
            if (hasOutOfRangeSlot)
            {
                throw new AppException("Shift range cannot exclude an existing time slot.");
            }
        }

        shift ??= new ScheduleShift { SchoolId = schoolId, AcademicTermId = term.Id };
        shift.Name = request.Name.Trim();
        shift.Code = request.Code.Trim().ToUpperInvariant();
        shift.StartsAtMinute = request.StartsAtMinute;
        shift.EndsAtMinute = request.EndsAtMinute;
        shift.UpdatedAt = DateTime.UtcNow;
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (shift.Id == 0)
        {
            dbContext.ScheduleShifts.Add(shift);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        var sectionIds = sections.Select(section => section.Id).ToArray();
        await dbContext.SectionShiftAssignments
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && (item.ShiftId == shift.Id || sectionIds.Contains(item.SectionId)))
            .ExecuteDeleteAsync(cancellationToken);
        dbContext.SectionShiftAssignments.AddRange(sections.Select(section => new SectionShiftAssignment
        {
            SchoolId = schoolId,
            SchoolYearId = term.SchoolYearId,
            AcademicTermId = term.Id,
            SectionId = section.Id,
            ShiftId = shift.Id,
            CreatedAt = DateTime.UtcNow
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return shift.Uuid;
    }

    public async Task<Guid> ArchiveShiftAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid shiftUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var shift = await dbContext.ScheduleShifts.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == shiftUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Schedule shift was not found in this school.", HttpStatusCode.NotFound);
        var hasActiveSlots = await dbContext.ScheduleTimeSlots.AnyAsync(slot =>
            slot.ShiftId == shift.Id && slot.ArchivedAt == null, cancellationToken);
        if (hasActiveSlots)
        {
            throw new AppException("Remove active time slots before archiving this shift.");
        }

        shift.IsActive = false;
        shift.ArchivedAt = DateTime.UtcNow;
        shift.UpdatedAt = DateTime.UtcNow;
        await dbContext.SectionShiftAssignments
            .Where(item => item.SchoolId == schoolId && item.ShiftId == shift.Id)
            .ExecuteDeleteAsync(cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return shift.Uuid;
    }

    public async Task<IReadOnlyList<ScheduleTimeSlotResponse>> ListTimeSlotsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid shiftUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var shift = await RequireShiftAsync(schoolId, shiftUuid, cancellationToken);
        return await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(slot => slot.SchoolId == schoolId && slot.ShiftId == shift.Id && slot.ArchivedAt == null)
            .OrderBy(slot => slot.DayOfWeek).ThenBy(slot => slot.Sequence).ThenBy(slot => slot.StartsAtMinute)
            .Select(slot => new ScheduleTimeSlotResponse(
                slot.Uuid, schoolUuid, shiftUuid, slot.DayOfWeek, slot.Sequence, slot.Label,
                slot.StartsAtMinute, slot.EndsAtMinute, slot.SlotType, slot.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<Guid> SaveTimeSlotAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid shiftUuid, Guid? timeSlotUuid,
        SaveScheduleTimeSlotRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var shift = await RequireShiftAsync(schoolId, shiftUuid, cancellationToken);
        if (request.StartsAtMinute < shift.StartsAtMinute || request.EndsAtMinute > shift.EndsAtMinute)
        {
            throw new AppException("Time slot must remain inside the shift range.");
        }

        var slot = timeSlotUuid.HasValue
            ? await dbContext.ScheduleTimeSlots.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.ShiftId == shift.Id
                && item.Uuid == timeSlotUuid.Value && item.ArchivedAt == null, cancellationToken)
            : null;
        if (timeSlotUuid.HasValue && slot is null)
        {
            throw new AppException("Schedule time slot was not found in this shift.", HttpStatusCode.NotFound);
        }

        slot ??= new ScheduleTimeSlot
        {
            SchoolId = schoolId,
            AcademicTermId = shift.AcademicTermId,
            ShiftId = shift.Id
        };
        slot.DayOfWeek = request.DayOfWeek;
        slot.Sequence = request.Sequence;
        slot.Label = request.Label.Trim();
        slot.StartsAtMinute = request.StartsAtMinute;
        slot.EndsAtMinute = request.EndsAtMinute;
        slot.SlotType = request.SlotType.Trim().ToLowerInvariant();
        slot.UpdatedAt = DateTime.UtcNow;
        if (slot.Id == 0) dbContext.ScheduleTimeSlots.Add(slot);
        await dbContext.SaveChangesAsync(cancellationToken);
        return slot.Uuid;
    }

    public async Task<Guid> ArchiveTimeSlotAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid timeSlotUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var slot = await dbContext.ScheduleTimeSlots.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == timeSlotUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Schedule time slot was not found in this school.", HttpStatusCode.NotFound);
        slot.IsActive = false;
        slot.ArchivedAt = DateTime.UtcNow;
        slot.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return slot.Uuid;
    }

    public async Task<IReadOnlyList<TeacherAvailabilityResponse>> ListAvailabilityAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var term = await RequireTermAsync(schoolId, academicTermUuid, cancellationToken);
        var windows = await dbContext.TeacherAvailabilityWindows.AsNoTracking()
            .Include(window => window.Teacher)
            .Where(window => window.SchoolId == schoolId && window.AcademicTermId == term.Id
                && window.ArchivedAt == null)
            .OrderBy(window => window.Teacher.LastName).ThenBy(window => window.Teacher.FirstName)
            .ThenBy(window => window.DayOfWeek).ThenBy(window => window.StartsAtMinute)
            .ToListAsync(cancellationToken);
        return windows.Select(window => new TeacherAvailabilityResponse(
            window.Uuid, schoolUuid, academicTermUuid, window.Teacher.Uuid,
            FullName(window.Teacher), window.DayOfWeek, window.StartsAtMinute,
            window.EndsAtMinute, window.AvailabilityType, window.Note)).ToArray();
    }

    public async Task<Guid> SaveAvailabilityAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, Guid? availabilityUuid,
        SaveTeacherAvailabilityRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var term = await RequireTermAsync(schoolId, academicTermUuid, cancellationToken);
        var teacher = await dbContext.Teachers.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == request.TeacherUuid
            && item.IsActive && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Teacher was not found in this school.");
        var window = availabilityUuid.HasValue
            ? await dbContext.TeacherAvailabilityWindows.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && item.Uuid == availabilityUuid.Value && item.ArchivedAt == null, cancellationToken)
            : null;
        if (availabilityUuid.HasValue && window is null)
        {
            throw new AppException("Teacher availability was not found in this academic term.", HttpStatusCode.NotFound);
        }

        window ??= new TeacherAvailabilityWindow
        {
            SchoolId = schoolId,
            AcademicTermId = term.Id,
            TeacherId = teacher.Id
        };
        window.TeacherId = teacher.Id;
        window.DayOfWeek = request.DayOfWeek;
        window.StartsAtMinute = request.StartsAtMinute;
        window.EndsAtMinute = request.EndsAtMinute;
        window.AvailabilityType = request.AvailabilityType.Trim().ToLowerInvariant();
        window.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        window.UpdatedAt = DateTime.UtcNow;
        if (window.Id == 0) dbContext.TeacherAvailabilityWindows.Add(window);
        await dbContext.SaveChangesAsync(cancellationToken);
        return window.Uuid;
    }

    public async Task<Guid> ArchiveAvailabilityAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid availabilityUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var window = await dbContext.TeacherAvailabilityWindows.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == availabilityUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Teacher availability was not found in this school.", HttpStatusCode.NotFound);
        window.ArchivedAt = DateTime.UtcNow;
        window.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return window.Uuid;
    }

    public async Task<IReadOnlyList<TeachingAssignmentResponse>> ListAssignmentsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var term = await RequireTermAsync(schoolId, academicTermUuid, cancellationToken);
        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Include(assignment => assignment.Teacher)
            .Include(assignment => assignment.Subject)
            .Include(assignment => assignment.Section)
            .Include(assignment => assignment.LearningGroup)
            .Include(assignment => assignment.PreferredRoom)
            .Where(assignment => assignment.SchoolId == schoolId
                && assignment.AcademicTermId == term.Id && assignment.IsActive
                && assignment.ArchivedAt == null)
            .ToListAsync(cancellationToken);
        return assignments
            .OrderBy(assignment => assignment.Section?.Name ?? assignment.LearningGroup?.Name)
            .ThenBy(assignment => assignment.Subject.Code)
            .ThenBy(assignment => assignment.Teacher.LastName)
            .Select(assignment => ToResponse(assignment, schoolUuid, academicTermUuid))
            .ToArray();
    }

    public async Task<Guid> SaveAssignmentAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, Guid? assignmentUuid,
        SaveTeachingAssignmentRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var term = await RequireTermAsync(schoolId, academicTermUuid, cancellationToken);
        var teacher = await dbContext.Teachers.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == request.TeacherUuid
            && item.IsActive && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Teacher was not found in this school.");
        var subject = await dbContext.Subjects.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == request.SubjectUuid && item.IsActive,
            cancellationToken)
            ?? throw new AppException("Subject was not found in this school.");
        var room = request.PreferredRoomUuid.HasValue
            ? await dbContext.Rooms.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.Uuid == request.PreferredRoomUuid.Value && item.IsActive,
                cancellationToken)
            : null;
        if (request.PreferredRoomUuid.HasValue && room is null)
        {
            throw new AppException("Preferred room was not found in this school.");
        }

        var targetType = request.TargetType.Trim().ToLowerInvariant();
        Section? section = null;
        LearningGroup? learningGroup = null;
        if (targetType == "section")
        {
            section = await dbContext.Sections.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.SchoolYearId == term.SchoolYearId
                && item.Uuid == request.TargetUuid && item.IsActive, cancellationToken)
                ?? throw new AppException("Target section was not found in this school year.");
        }
        else if (targetType == "learning_group")
        {
            learningGroup = await dbContext.LearningGroups.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.SchoolYearId == term.SchoolYearId
                && item.Uuid == request.TargetUuid && item.IsActive && item.ArchivedAt == null
                && (item.AcademicTermId == null || item.AcademicTermId == term.Id), cancellationToken)
                ?? throw new AppException("Target learning group was not found in this academic term.");
        }
        else
        {
            throw new AppException("Target type must be section or learning_group.");
        }

        var duplicateAssignment = section is not null
            ? await dbContext.TeachingAssignments.AnyAsync(item =>
                item.SchoolId == schoolId
                && item.AcademicTermId == term.Id
                && item.SubjectId == subject.Id
                && item.IsActive
                && item.ArchivedAt == null
                && (!assignmentUuid.HasValue || item.Uuid != assignmentUuid.Value)
                && item.SectionId == section.Id
                && item.LearningGroupId == null,
                cancellationToken)
            : await dbContext.TeachingAssignments.AnyAsync(item =>
                item.SchoolId == schoolId
                && item.AcademicTermId == term.Id
                && item.SubjectId == subject.Id
                && item.IsActive
                && item.ArchivedAt == null
                && (!assignmentUuid.HasValue || item.Uuid != assignmentUuid.Value)
                && item.SectionId == null
                && item.LearningGroupId == learningGroup!.Id,
                cancellationToken);
        if (duplicateAssignment)
        {
            var targetLabel = section?.Name ?? learningGroup!.Name;
            throw new AppException(
                $"{subject.Code} is already assigned to {targetLabel} in this academic term.",
                HttpStatusCode.Conflict);
        }

        var assignment = assignmentUuid.HasValue
            ? await dbContext.TeachingAssignments.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && item.Uuid == assignmentUuid.Value && item.IsActive && item.ArchivedAt == null,
                cancellationToken)
            : null;
        if (assignmentUuid.HasValue && assignment is null)
        {
            throw new AppException("Teaching assignment was not found in this academic term.", HttpStatusCode.NotFound);
        }

        assignment ??= new TeachingAssignment
        {
            SchoolId = schoolId,
            SchoolYearId = term.SchoolYearId,
            AcademicTermId = term.Id
        };
        assignment.TeacherId = teacher.Id;
        assignment.SubjectId = subject.Id;
        assignment.SectionId = section?.Id;
        assignment.LearningGroupId = learningGroup?.Id;
        assignment.MeetingsPerWeek = request.MeetingsPerWeek;
        assignment.MeetingDurationMinutes = request.MeetingDurationMinutes;
        assignment.RequiredInstructionalMinutes = request.RequiredInstructionalMinutes;
        assignment.ConsecutivePeriods = request.ConsecutivePeriods;
        assignment.RequiredRoomType = string.IsNullOrWhiteSpace(request.RequiredRoomType)
            ? null : request.RequiredRoomType.Trim();
        assignment.PreferredRoomId = room?.Id;
        assignment.IsLocked = request.IsLocked;
        assignment.UpdatedAt = DateTime.UtcNow;
        if (assignment.Id == 0) dbContext.TeachingAssignments.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);
        return assignment.Uuid;
    }

    public async Task<Guid> ArchiveAssignmentAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid assignmentUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var assignment = await dbContext.TeachingAssignments.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == assignmentUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Teaching assignment was not found in this school.", HttpStatusCode.NotFound);
        assignment.IsActive = false;
        assignment.ArchivedAt = DateTime.UtcNow;
        assignment.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return assignment.Uuid;
    }

    public async Task<TeacherLoadPolicyResponse> GetTeacherLoadPolicyAsync(
        AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var school = await dbContext.Schools.AsNoTracking().SingleAsync(item => item.Id == schoolId, cancellationToken);
        var policy = await CurrentPolicyAsync(cancellationToken);
        return ToPolicyResponse(policy, AppliesToDepEdWorkload(school.SchoolType));
    }

    public async Task<TeacherLoadLimitsResponse> SaveTeacherLoadLimitsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid teacherUuid,
        SaveTeacherLoadLimitsRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var school = await dbContext.Schools.AsNoTracking().SingleAsync(item => item.Id == schoolId, cancellationToken);
        var policy = await CurrentPolicyAsync(cancellationToken);
        var policyApplies = AppliesToDepEdWorkload(school.SchoolType);
        var overloadRequested = request.MaxDailyMinutes > policy.OrdinaryDailyMinutes
            || request.MaxWeeklyMinutes > policy.OrdinaryWeeklyMinutes;
        if (policyApplies && request.MaxDailyMinutes > policy.OverloadDailyCeilingMinutes)
        {
            throw new AppException("Daily teacher load exceeds the applicable DepEd overload ceiling.");
        }
        if (policyApplies && request.MaxWeeklyMinutes > policy.OverloadWeeklyCeilingMinutes)
        {
            throw new AppException("Weekly teacher load exceeds the applicable DepEd overload ceiling.");
        }
        if (policyApplies && overloadRequested
            && string.IsNullOrWhiteSpace(request.OverloadAuthorizationReference))
        {
            throw new AppException("An overload authorization reference is required above the ordinary workload limits.");
        }

        var teacher = await dbContext.Teachers.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == teacherUuid
            && item.IsActive && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Teacher was not found in this school.", HttpStatusCode.NotFound);
        teacher.MaxDailyMinutes = request.MaxDailyMinutes;
        teacher.MaxWeeklyMinutes = request.MaxWeeklyMinutes;
        teacher.OverloadAuthorizationReference = policyApplies && overloadRequested
            ? request.OverloadAuthorizationReference.Trim() : null;
        teacher.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new TeacherLoadLimitsResponse(
            teacher.Uuid,
            teacher.MaxDailyMinutes,
            teacher.MaxWeeklyMinutes,
            teacher.OverloadAuthorizationReference,
            policyApplies ? policy.Uuid : null,
            policyApplies);
    }

    private async Task<AcademicTerm> RequireTermAsync(
        long schoolId, Guid termUuid, CancellationToken cancellationToken) =>
        await dbContext.AcademicTerms.SingleOrDefaultAsync(term =>
            term.SchoolId == schoolId && term.Uuid == termUuid
            && term.IsActive && term.ArchivedAt == null, cancellationToken)
        ?? throw new AppException("Academic term was not found in this school.", HttpStatusCode.BadRequest);

    private async Task<ScheduleShift> RequireShiftAsync(
        long schoolId, Guid shiftUuid, CancellationToken cancellationToken) =>
        await dbContext.ScheduleShifts.SingleOrDefaultAsync(shift =>
            shift.SchoolId == schoolId && shift.Uuid == shiftUuid
            && shift.IsActive && shift.ArchivedAt == null, cancellationToken)
        ?? throw new AppException("Schedule shift was not found in this school.", HttpStatusCode.NotFound);

    private async Task<WorkloadPolicyVersion> CurrentPolicyAsync(CancellationToken cancellationToken) =>
        await dbContext.WorkloadPolicyVersions.AsNoTracking()
            .OrderByDescending(policy => policy.EffectiveFrom)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new AppException("Teacher workload policy is unavailable.", HttpStatusCode.NotFound);

    private static TeachingAssignmentResponse ToResponse(
        TeachingAssignment assignment, Guid schoolUuid, Guid academicTermUuid) =>
        new(
            assignment.Uuid,
            schoolUuid,
            academicTermUuid,
            assignment.Teacher.Uuid,
            FullName(assignment.Teacher),
            assignment.Subject.Uuid,
            assignment.Subject.Code,
            assignment.Subject.Name,
            assignment.Section is not null ? "section" : "learning_group",
            assignment.Section?.Uuid ?? assignment.LearningGroup!.Uuid,
            assignment.Section?.Name ?? assignment.LearningGroup!.Name,
            assignment.MeetingsPerWeek,
            assignment.MeetingDurationMinutes,
            assignment.RequiredInstructionalMinutes,
            assignment.ConsecutivePeriods,
            assignment.RequiredRoomType,
            assignment.PreferredRoom?.Uuid,
            assignment.PreferredRoom?.Name,
            assignment.IsLocked);

    private static TeacherLoadPolicyResponse ToPolicyResponse(
        WorkloadPolicyVersion policy, bool policyApplies) => new(
            policy.Uuid,
            policy.Code,
            policy.Title,
            policyApplies,
            policy.OrdinaryDailyMinutes,
            policy.OrdinaryWeeklyMinutes,
            policy.OverloadDailyCeilingMinutes,
            policy.OverloadWeeklyCeilingMinutes,
            policy.WorkdayMinutes,
            policy.ClassAdvisingDailyMinutes,
            policy.SourceReference,
            policy.SourceUrl,
            policy.ImplementationSourceUrl,
            policy.ReviewedOn,
            policy.EffectiveFrom);

    private static string FullName(Teacher teacher) =>
        string.Join(' ', new[] { teacher.FirstName, teacher.MiddleName, teacher.LastName }
            .Where(value => !string.IsNullOrWhiteSpace(value)));

    private static bool AppliesToDepEdWorkload(string schoolType) =>
        schoolType is "public_secondary" or "public_integrated" or "science_high_school";
}
