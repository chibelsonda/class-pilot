using System.Net;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.Substitutions.Entities;
using ClassPilot.Api.Features.Substitutions.Requests;
using ClassPilot.Api.Features.Substitutions.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Substitutions.Services;

public sealed class SubstitutionsService(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<ManagedTeacherAbsenceResponse>> ListAbsencesForReviewAsync(AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, false, cancellationToken);
        var absences = await dbContext.TeacherAbsences.AsNoTracking().Include(item => item.Teacher).Include(item => item.AcademicTerm)
            .Where(item => item.SchoolId == access.SchoolId).OrderBy(item => item.Status == "pending" ? 0 : 1).ThenBy(item => item.AbsenceDate)
            .ToListAsync(cancellationToken);
        return absences.Select(item => new ManagedTeacherAbsenceResponse(item.Uuid, item.Teacher.Uuid, FullName(item.Teacher), item.AcademicTerm.Uuid, item.AcademicTerm.Name, item.AbsenceDate, item.Category, item.Reason, item.Status, item.ReviewNote, ToOffset(item.CreatedAt), item.ReviewedAt == null ? null : ToOffset(item.ReviewedAt.Value))).ToArray();
    }

    public async Task<AbsenceReviewResponse> ReviewAbsenceAsync(AuthenticatedUser user, Guid schoolUuid, Guid absenceUuid, ReviewTeacherAbsenceRequest request, CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, true, cancellationToken);
        var absence = await dbContext.TeacherAbsences.SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == absenceUuid && item.Status == "pending", cancellationToken)
            ?? throw new AppException("Only pending absences can be reviewed.", HttpStatusCode.Conflict);
        absence.Status = request.Decision; absence.ReviewedBy = user.UserId; absence.ReviewedAt = DateTime.UtcNow; absence.ReviewNote = string.IsNullOrWhiteSpace(request.ReviewNote) ? null : request.ReviewNote.Trim(); absence.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(absence.Uuid, absence.Status, ToOffset(absence.ReviewedAt!.Value));
    }

    public async Task<IReadOnlyList<PublishedEntryForDateResponse>> ListPublishedEntriesForDateAsync(AuthenticatedUser user, Guid schoolUuid, DateOnly occurrenceDate, CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, false, cancellationToken);
        var entries = await PublishedEntriesQuery(access.SchoolId, occurrenceDate).ToListAsync(cancellationToken);
        var entryIds = entries.Select(item => item.Id).ToArray();
        var exceptions = await dbContext.ScheduleExceptions.AsNoTracking().Where(item => entryIds.Contains(item.ScheduleEntryId) && item.OccurrenceDate == occurrenceDate && (item.Status == "pending" || item.Status == "approved")).ToDictionaryAsync(item => item.ScheduleEntryId, cancellationToken);
        var absences = await dbContext.TeacherAbsences.AsNoTracking().Where(item => entries.Select(entry => entry.TeachingAssignment.TeacherId).Contains(item.TeacherId) && item.AbsenceDate == occurrenceDate && item.Status == "approved").ToDictionaryAsync(item => item.TeacherId, cancellationToken);
        return entries.Select(entry =>
        {
            exceptions.TryGetValue(entry.Id, out var exception); absences.TryGetValue(entry.TeachingAssignment.TeacherId, out var absence);
            var assignment = entry.TeachingAssignment;
            return new PublishedEntryForDateResponse(entry.Uuid, assignment.Teacher.Uuid, FullName(assignment.Teacher), assignment.Subject.Uuid, assignment.Subject.Code, assignment.Subject.Name, assignment.Section?.Uuid ?? assignment.LearningGroup?.Uuid ?? Guid.Empty, assignment.Section?.Name ?? assignment.LearningGroup?.Name ?? "Unknown target", entry.Room.Uuid, entry.Room.Name, entry.StartsAtMinute, entry.EndsAtMinute, absence?.Uuid, exception?.Uuid, exception?.Status);
        }).ToArray();
    }

    public async Task<IReadOnlyList<SubstituteRecommendationResponse>> RecommendSubstitutesAsync(AuthenticatedUser user, Guid schoolUuid, Guid entryUuid, DateOnly occurrenceDate, CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, false, cancellationToken);
        var entry = await RequirePublishedEntryAsync(access.SchoolId, entryUuid, occurrenceDate, cancellationToken);
        var candidates = await dbContext.Teachers.AsNoTracking().Include(item => item.Department).Include(item => item.Specializations)
            .Where(item => item.SchoolId == access.SchoolId && item.IsActive && item.ArchivedAt == null && item.Id != entry.TeachingAssignment.TeacherId).ToListAsync(cancellationToken);
        var entries = await dbContext.ScheduleEntries.AsNoTracking().Include(item => item.TeachingAssignment)
            .Where(item => item.SchoolId == access.SchoolId && item.ScheduleVersionId == entry.ScheduleVersionId && item.DayOfWeek == entry.DayOfWeek).ToListAsync(cancellationToken);
        var unavailable = await dbContext.TeacherAvailabilityWindows.AsNoTracking().Where(item => item.AcademicTermId == entry.ScheduleVersion.AcademicTermId && item.DayOfWeek == entry.DayOfWeek && item.AvailabilityType == "unavailable" && item.ArchivedAt == null).ToListAsync(cancellationToken);
        var approvedSubstitutions = await dbContext.SubstitutionAssignments.AsNoTracking().Include(item => item.ScheduleException)
            .ThenInclude(item => item.ScheduleEntry)
            .Where(item => item.SchoolId == access.SchoolId && item.ScheduleException.OccurrenceDate == occurrenceDate && item.ScheduleException.Status == "approved").ToListAsync(cancellationToken);
        return candidates.Where(candidate => candidate.Specializations.Any(item => item.SubjectId == entry.TeachingAssignment.SubjectId))
            .Select(candidate =>
            {
                var projected = entries.Where(item => item.TeachingAssignment.TeacherId == candidate.Id).Sum(item => item.EndsAtMinute - item.StartsAtMinute) + entry.EndsAtMinute - entry.StartsAtMinute;
                var blocked = unavailable.Any(item => item.TeacherId == candidate.Id && Overlaps(item.StartsAtMinute, item.EndsAtMinute, entry.StartsAtMinute, entry.EndsAtMinute)) || entries.Any(item => item.TeachingAssignment.TeacherId == candidate.Id && Overlaps(item.StartsAtMinute, item.EndsAtMinute, entry.StartsAtMinute, entry.EndsAtMinute)) || approvedSubstitutions.Any(item => item.SubstituteTeacherId == candidate.Id && Overlaps(item.ScheduleException.ScheduleEntry.StartsAtMinute, item.ScheduleException.ScheduleEntry.EndsAtMinute, entry.StartsAtMinute, entry.EndsAtMinute));
                return new { Candidate = candidate, Projected = projected, Blocked = blocked };
            }).Where(item => !item.Blocked && item.Projected <= item.Candidate.MaxDailyMinutes)
            .OrderByDescending(item => Math.Max(0, 100 - (int)Math.Round(item.Projected / (double)Math.Max(1, item.Candidate.MaxDailyMinutes) * 50))).ThenBy(item => item.Projected).Select(item => new SubstituteRecommendationResponse(item.Candidate.Uuid, FullName(item.Candidate), item.Candidate.Department?.Name, item.Projected, item.Candidate.MaxDailyMinutes, Math.Max(0, 100 - (int)Math.Round(item.Projected / (double)Math.Max(1, item.Candidate.MaxDailyMinutes) * 50)))).ToArray();
    }

    public async Task<SubstitutionMutationResponse> SaveExceptionAsync(AuthenticatedUser user, Guid schoolUuid, SaveScheduleExceptionRequest request, CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, true, cancellationToken);
        var entry = await RequirePublishedEntryAsync(access.SchoolId, request.EntryUuid, request.OccurrenceDate, cancellationToken);
        var exception = new ScheduleException { SchoolId = access.SchoolId, ScheduleEntryId = entry.Id, OccurrenceDate = request.OccurrenceDate, ExceptionType = request.ExceptionType, Reason = request.Reason.Trim(), CreatedBy = user.UserId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        if (request.ExceptionType == "substitution")
        {
            var absence = await dbContext.TeacherAbsences.SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == request.AbsenceUuid && item.TeacherId == entry.TeachingAssignment.TeacherId && item.AbsenceDate == request.OccurrenceDate && item.Status == "approved", cancellationToken) ?? throw new AppException("Select an approved matching absence.");
            var substitute = await dbContext.Teachers.Include(item => item.Specializations).SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == request.SubstituteTeacherUuid && item.IsActive && item.ArchivedAt == null, cancellationToken) ?? throw new AppException("Select an active substitute.");
            exception.TeacherAbsenceId = absence.Id;
            exception.SubstitutionAssignments.Add(new SubstitutionAssignment { SchoolId = access.SchoolId, AbsentTeacherId = entry.TeachingAssignment.TeacherId, SubstituteTeacherId = substitute.Id, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        }
        else if (request.ExceptionType == "room_change")
        {
            var room = await dbContext.Rooms.SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == request.ReplacementRoomUuid && item.IsActive, cancellationToken) ?? throw new AppException("Select an active replacement room.");
            exception.ReplacementRoomId = room.Id;
        }
        if (await dbContext.ScheduleExceptions.AnyAsync(item => item.ScheduleEntryId == entry.Id && item.OccurrenceDate == request.OccurrenceDate && (item.Status == "pending" || item.Status == "approved"), cancellationToken)) throw new AppException("An open exception already exists for this meeting and date.", HttpStatusCode.Conflict);
        dbContext.ScheduleExceptions.Add(exception);
        await dbContext.SaveChangesAsync(cancellationToken);
        await ValidateExceptionAsync(exception, entry, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(exception.Uuid, exception.Status);
    }

    public async Task<IReadOnlyList<ScheduleExceptionResponse>> ListExceptionsAsync(AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, false, cancellationToken);
        var exceptions = await dbContext.ScheduleExceptions.AsNoTracking().Include(item => item.ScheduleEntry).ThenInclude(item => item.TeachingAssignment).ThenInclude(item => item.Teacher).Include(item => item.ScheduleEntry).ThenInclude(item => item.TeachingAssignment).ThenInclude(item => item.Subject).Include(item => item.ScheduleEntry).ThenInclude(item => item.TeachingAssignment).ThenInclude(item => item.Section).Include(item => item.ScheduleEntry).ThenInclude(item => item.TeachingAssignment).ThenInclude(item => item.LearningGroup).Include(item => item.ScheduleEntry).ThenInclude(item => item.Room).Include(item => item.ReplacementRoom).Include(item => item.SubstitutionAssignments).ThenInclude(item => item.SubstituteTeacher).Where(item => item.SchoolId == access.SchoolId).OrderByDescending(item => item.OccurrenceDate).ThenBy(item => item.ScheduleEntry.StartsAtMinute).ToListAsync(cancellationToken);
        return exceptions.Select(item => new ScheduleExceptionResponse(item.Uuid, item.OccurrenceDate, item.ExceptionType, item.Status, item.ScheduleEntry.TeachingAssignment.Subject.Name, item.ScheduleEntry.TeachingAssignment.Section?.Name ?? item.ScheduleEntry.TeachingAssignment.LearningGroup?.Name ?? "Unknown target", item.ScheduleEntry.StartsAtMinute, item.ScheduleEntry.EndsAtMinute, FullName(item.ScheduleEntry.TeachingAssignment.Teacher), item.SubstitutionAssignments.Select(substitution => substitution.SubstituteTeacher).Select(FullName).FirstOrDefault(), item.ScheduleEntry.Room.Name, item.ReplacementRoom?.Name, item.Reason, item.ReviewNote, ToOffset(item.CreatedAt), item.ReviewedAt == null ? null : ToOffset(item.ReviewedAt.Value))).ToArray();
    }

    public async Task<ScheduleExceptionReviewResponse> ReviewExceptionAsync(AuthenticatedUser user, Guid schoolUuid, Guid exceptionUuid, ReviewScheduleExceptionRequest request, CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, true, cancellationToken);
        var exception = await dbContext.ScheduleExceptions.Include(item => item.ScheduleEntry).ThenInclude(item => item.TeachingAssignment).Include(item => item.TeacherAbsence).Include(item => item.SubstitutionAssignments).SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == exceptionUuid && item.Status == "pending", cancellationToken) ?? throw new AppException("Only pending schedule exceptions can be reviewed.", HttpStatusCode.Conflict);
        if (request.Decision == "approved") await ValidateExceptionAsync(exception, exception.ScheduleEntry, cancellationToken);
        exception.Status = request.Decision; exception.ReviewedBy = user.UserId; exception.ReviewedAt = DateTime.UtcNow; exception.ReviewNote = string.IsNullOrWhiteSpace(request.ReviewNote) ? null : request.ReviewNote.Trim(); exception.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(exception.Uuid, exception.Status, ToOffset(exception.ReviewedAt!.Value));
    }

    private IQueryable<ScheduleEntry> PublishedEntriesQuery(long schoolId, DateOnly occurrenceDate)
    {
        var dayOfWeek = (short)(((int)occurrenceDate.DayOfWeek + 6) % 7 + 1);
        return dbContext.ScheduleEntries.AsNoTracking().Include(item => item.ScheduleVersion).Include(item => item.TeachingAssignment).ThenInclude(item => item.Teacher).Include(item => item.TeachingAssignment).ThenInclude(item => item.Subject).Include(item => item.TeachingAssignment).ThenInclude(item => item.Section).Include(item => item.TeachingAssignment).ThenInclude(item => item.LearningGroup).Include(item => item.Room).Where(item => item.SchoolId == schoolId && item.ScheduleVersion.Status == "published" && dbContext.AcademicTerms.Any(term => term.Id == item.ScheduleVersion.AcademicTermId && term.StartsOn <= occurrenceDate && term.EndsOn >= occurrenceDate) && item.DayOfWeek == dayOfWeek);
    }

    private async Task<ScheduleEntry> RequirePublishedEntryAsync(long schoolId, Guid entryUuid, DateOnly occurrenceDate, CancellationToken cancellationToken)
    {
        var entry = await PublishedEntriesQuery(schoolId, occurrenceDate).SingleOrDefaultAsync(item => item.Uuid == entryUuid, cancellationToken) ?? throw new AppException("Select a published meeting on the requested date.");
        return entry;
    }

    private async Task ValidateExceptionAsync(ScheduleException exception, ScheduleEntry entry, CancellationToken cancellationToken)
    {
        if (exception.ExceptionType == "substitution")
        {
            var substitution = await dbContext.SubstitutionAssignments.Include(item => item.SubstituteTeacher).ThenInclude(item => item.Specializations).SingleAsync(item => item.ScheduleExceptionId == exception.Id, cancellationToken);
            if (exception.TeacherAbsence is null) exception.TeacherAbsence = await dbContext.TeacherAbsences.SingleAsync(item => item.Id == exception.TeacherAbsenceId, cancellationToken);
            if (exception.TeacherAbsence.Status != "approved" || exception.TeacherAbsence.AbsenceDate != exception.OccurrenceDate || exception.TeacherAbsence.TeacherId != entry.TeachingAssignment.TeacherId || substitution.AbsentTeacherId != entry.TeachingAssignment.TeacherId || !substitution.SubstituteTeacher.IsActive || substitution.SubstituteTeacher.ArchivedAt is not null || !substitution.SubstituteTeacher.Specializations.Any(item => item.SubjectId == entry.TeachingAssignment.SubjectId)) throw new AppException("The approved absence and substitute do not match this meeting.");
            if (await HasTeacherConflictAsync(entry, substitution.SubstituteTeacherId, exception, cancellationToken)) throw new AppException("The substitute has a schedule conflict.", HttpStatusCode.Conflict);
            var dailyMinutes = (await dbContext.ScheduleEntries.AsNoTracking().Where(item => item.ScheduleVersionId == entry.ScheduleVersionId && item.DayOfWeek == entry.DayOfWeek && item.TeachingAssignment.TeacherId == substitution.SubstituteTeacherId).Select(item => (int)item.EndsAtMinute - (int)item.StartsAtMinute).ToListAsync(cancellationToken)).Sum();
            if (dailyMinutes + entry.EndsAtMinute - entry.StartsAtMinute > substitution.SubstituteTeacher.MaxDailyMinutes) throw new AppException("The substitution exceeds the teacher daily load limit.");
        }
        if (exception.ExceptionType == "room_change" && await dbContext.ScheduleEntries.AsNoTracking().AnyAsync(item => item.ScheduleVersionId == entry.ScheduleVersionId && item.Id != entry.Id && item.RoomId == exception.ReplacementRoomId && item.DayOfWeek == entry.DayOfWeek && item.StartsAtMinute < entry.EndsAtMinute && entry.StartsAtMinute < item.EndsAtMinute, cancellationToken)) throw new AppException("The replacement room has a schedule conflict.", HttpStatusCode.Conflict);
    }

    private async Task<bool> HasTeacherConflictAsync(ScheduleEntry entry, long teacherId, ScheduleException exception, CancellationToken cancellationToken)
    {
        var scheduled = await dbContext.ScheduleEntries.AsNoTracking().Include(item => item.TeachingAssignment).Where(item => item.ScheduleVersionId == entry.ScheduleVersionId && item.DayOfWeek == entry.DayOfWeek && item.TeachingAssignment.TeacherId == teacherId && item.Id != entry.Id).ToListAsync(cancellationToken);
        return scheduled.Any(item => Overlaps(item.StartsAtMinute, item.EndsAtMinute, entry.StartsAtMinute, entry.EndsAtMinute));
    }

    private async Task<Access> RequireAccessAsync(AuthenticatedUser user, Guid schoolUuid, bool manage, CancellationToken cancellationToken)
    {
        var allowed = manage ? new[] { "school_administrator", "school_scheduler", "principal", "department_head" } : new[] { "school_administrator", "school_scheduler", "principal", "department_head" };
        var access = await dbContext.SchoolMemberships.Where(item => item.User.Uuid == user.UserId && item.Status == "active" && item.School.Uuid == schoolUuid && item.School.Status == "active" && item.MembershipRoles.Any(role => allowed.Contains(role.Role.Code))).Select(item => new Access(item.SchoolId, item.UserId)).SingleOrDefaultAsync(cancellationToken);
        return access ?? throw new AppException("You are not authorized to access substitutions for this school.", HttpStatusCode.Forbidden);
    }

    private static bool Overlaps(short firstStart, short firstEnd, short secondStart, short secondEnd) => firstStart < secondEnd && secondStart < firstEnd;
    private static string FullName(ClassPilot.Api.Features.Teachers.Entities.Teacher teacher) => string.Join(' ', new[] { teacher.FirstName, teacher.MiddleName, teacher.LastName }.Where(value => !string.IsNullOrWhiteSpace(value)));
    private static DateTimeOffset ToOffset(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    private sealed record Access(long SchoolId, long UserId);
}
