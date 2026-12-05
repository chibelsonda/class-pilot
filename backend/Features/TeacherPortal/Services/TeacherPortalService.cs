using System.Net;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.Substitutions.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using ClassPilot.Api.Features.TeacherPortal.Requests;
using ClassPilot.Api.Features.TeacherPortal.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.TeacherPortal.Services;

public sealed class TeacherPortalService(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<TeacherAccountLinkOptionResponse>> ListAccountLinkOptionsAsync(AuthenticatedUser user, Guid schoolUuid, Guid teacherUuid, CancellationToken cancellationToken)
    {
        var schoolId = await RequireManagerSchoolIdAsync(user, schoolUuid, cancellationToken);
        var teacher = await dbContext.Teachers.SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == teacherUuid && item.IsActive && item.ArchivedAt == null, cancellationToken) ?? throw new AppException("Teacher was not found.", HttpStatusCode.NotFound);
        var candidates = await dbContext.SchoolMemberships.AsNoTracking().Include(item => item.User).Include(item => item.MembershipRoles).ThenInclude(item => item.Role).Where(item => item.SchoolId == schoolId && item.Status == "active" && item.MembershipRoles.Any(role => role.Role.Code == "teacher")).ToListAsync(cancellationToken);
        var linkedUsers = await dbContext.Teachers.AsNoTracking().Where(item => item.SchoolId == schoolId && item.AuthUserId != null).ToDictionaryAsync(item => item.AuthUserId!.Value, cancellationToken);
        return candidates.OrderBy(item => item.User.DisplayName).Select(item => new TeacherAccountLinkOptionResponse(item.Uuid, item.User.DisplayName, item.User.Email, item.User.Uuid == teacher.AuthUserId, linkedUsers.GetValueOrDefault(item.User.Uuid)?.Uuid, linkedUsers.GetValueOrDefault(item.User.Uuid) is { } linked ? FullName(linked) : null)).ToArray();
    }

    public async Task<TeacherAccountLinkResponse> SetAccountLinkAsync(AuthenticatedUser user, Guid schoolUuid, Guid teacherUuid, SetTeacherAccountLinkRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await RequireManagerSchoolIdAsync(user, schoolUuid, cancellationToken);
        var teacher = await dbContext.Teachers.SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == teacherUuid && item.IsActive && item.ArchivedAt == null, cancellationToken) ?? throw new AppException("Teacher was not found.", HttpStatusCode.NotFound);
        var membership = request.MembershipUuid.HasValue ? await dbContext.SchoolMemberships.Include(item => item.User).Include(item => item.MembershipRoles).ThenInclude(item => item.Role).SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == request.MembershipUuid.Value && item.Status == "active" && item.MembershipRoles.Any(role => role.Role.Code == "teacher"), cancellationToken) : null;
        if (request.MembershipUuid.HasValue && membership is null) throw new AppException("The teacher account was not found in this school.");
        if (membership is not null && await dbContext.Teachers.AnyAsync(item => item.SchoolId == schoolId && item.AuthUserId == membership.User.Uuid && item.Id != teacher.Id && item.ArchivedAt == null, cancellationToken)) throw new AppException("That account is already linked to another teacher.", HttpStatusCode.Conflict);
        teacher.AuthUserId = membership?.User.Uuid;
        teacher.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(teacher.Uuid, membership?.Uuid, membership?.User.DisplayName, membership?.User.Email);
    }

    public async Task<TeacherPortalContextResponse?> GetContextAsync(AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var term = await dbContext.AcademicTerms.AsNoTracking().Where(item => item.SchoolId == teacher.SchoolId && item.ArchivedAt == null).OrderByDescending(item => item.IsActive).ThenBy(item => item.Sequence).FirstOrDefaultAsync(cancellationToken);
        var version = term is null ? null : await dbContext.ScheduleVersions.AsNoTracking().Where(item => item.SchoolId == teacher.SchoolId && item.AcademicTermId == term.Id && item.Status == "published").OrderByDescending(item => item.VersionNumber).FirstOrDefaultAsync(cancellationToken);
        var entries = version is null ? [] : await dbContext.ScheduleEntries.AsNoTracking().Include(item => item.TeachingAssignment).ThenInclude(item => item.Subject).Include(item => item.TeachingAssignment).ThenInclude(item => item.Section).Include(item => item.TeachingAssignment).ThenInclude(item => item.LearningGroup).Where(item => item.ScheduleVersionId == version.Id && item.TeachingAssignment.TeacherId == teacher.Id).ToListAsync(cancellationToken);
        return new TeacherPortalContextResponse(teacher.Uuid, FullName(teacher), teacher.EmployeeNumber, teacher.Department?.Name, teacher.MaxDailyMinutes, teacher.MaxWeeklyMinutes, term?.Uuid, term?.Name, version?.Uuid, version?.VersionNumber, version?.PublishedAt == null ? null : ToOffset(version.PublishedAt.Value), entries.Sum(item => item.EndsAtMinute - item.StartsAtMinute), entries.Select(item => item.TeachingAssignment.SubjectId).Distinct().LongCount(), entries.Select(item => item.TeachingAssignment.SectionId ?? item.TeachingAssignment.LearningGroupId).Distinct().LongCount());
    }

    public async Task<IReadOnlyList<TeacherPortalScheduleEntryResponse>> ListPublishedScheduleAsync(AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var term = await dbContext.AcademicTerms.SingleOrDefaultAsync(item => item.SchoolId == teacher.SchoolId && item.Uuid == academicTermUuid && item.ArchivedAt == null, cancellationToken) ?? throw new AppException("Academic term was not found.");
        var entries = await dbContext.ScheduleEntries.AsNoTracking().Include(item => item.ScheduleVersion).Include(item => item.ScheduleTimeSlot).Include(item => item.Room).Include(item => item.TeachingAssignment).ThenInclude(item => item.Subject).Include(item => item.TeachingAssignment).ThenInclude(item => item.Section).Include(item => item.TeachingAssignment).ThenInclude(item => item.LearningGroup).Where(item => item.SchoolId == teacher.SchoolId && item.ScheduleVersion.AcademicTermId == term.Id && item.ScheduleVersion.Status == "published" && item.TeachingAssignment.TeacherId == teacher.Id).ToListAsync(cancellationToken);
        return entries.Select(item => new TeacherPortalScheduleEntryResponse(item.Uuid, item.TeachingAssignment.Uuid, item.MeetingIndex, item.TeachingAssignment.Subject.Uuid, item.TeachingAssignment.Subject.Code, item.TeachingAssignment.Subject.Name, item.TeachingAssignment.Section?.Uuid ?? item.TeachingAssignment.LearningGroup?.Uuid ?? Guid.Empty, item.TeachingAssignment.Section?.Name ?? item.TeachingAssignment.LearningGroup?.Name ?? "Unknown target", item.Room.Uuid, item.Room.Name, item.ScheduleTimeSlot?.Uuid ?? Guid.Empty, item.DayOfWeek, item.StartsAtMinute, item.EndsAtMinute)).ToArray();
    }

    public async Task<IReadOnlyList<TeacherPortalAvailabilityResponse>> ListAvailabilityAsync(AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var termId = await RequireTermIdAsync(teacher.SchoolId, academicTermUuid, cancellationToken);
        return await dbContext.TeacherAvailabilityWindows.AsNoTracking().Where(item => item.SchoolId == teacher.SchoolId && item.TeacherId == teacher.Id && item.AcademicTermId == termId && item.ArchivedAt == null).OrderBy(item => item.DayOfWeek).ThenBy(item => item.StartsAtMinute).Select(item => new TeacherPortalAvailabilityResponse(item.Uuid, item.DayOfWeek, item.StartsAtMinute, item.EndsAtMinute, item.AvailabilityType, item.Note)).ToListAsync(cancellationToken);
    }

    public async Task<TeacherPortalAvailabilityMutationResponse> SaveAvailabilityAsync(AuthenticatedUser user, Guid schoolUuid, SaveTeacherAvailabilityRequest request, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var termId = await RequireTermIdAsync(teacher.SchoolId, request.AcademicTermUuid, cancellationToken);
        var item = request.AvailabilityUuid.HasValue ? await dbContext.TeacherAvailabilityWindows.SingleOrDefaultAsync(candidate => candidate.SchoolId == teacher.SchoolId && candidate.TeacherId == teacher.Id && candidate.Uuid == request.AvailabilityUuid.Value, cancellationToken) : null;
        if (request.AvailabilityUuid.HasValue && item is null) throw new AppException("Availability window was not found.", HttpStatusCode.NotFound);
        item ??= new TeacherAvailabilityWindow { SchoolId = teacher.SchoolId, TeacherId = teacher.Id, AcademicTermId = termId, CreatedAt = DateTime.UtcNow };
        item.AcademicTermId = termId; item.DayOfWeek = request.DayOfWeek; item.StartsAtMinute = request.StartsAtMinute; item.EndsAtMinute = request.EndsAtMinute; item.AvailabilityType = request.AvailabilityType; item.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(); item.ArchivedAt = null; item.UpdatedAt = DateTime.UtcNow;
        if (item.Id == 0) dbContext.TeacherAvailabilityWindows.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(item.Uuid);
    }

    public async Task<TeacherPortalAvailabilityMutationResponse> ArchiveAvailabilityAsync(AuthenticatedUser user, Guid schoolUuid, Guid availabilityUuid, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var item = await dbContext.TeacherAvailabilityWindows.SingleOrDefaultAsync(candidate => candidate.SchoolId == teacher.SchoolId && candidate.TeacherId == teacher.Id && candidate.Uuid == availabilityUuid && candidate.ArchivedAt == null, cancellationToken) ?? throw new AppException("Availability window was not found.", HttpStatusCode.NotFound);
        item.ArchivedAt = DateTime.UtcNow; item.UpdatedAt = DateTime.UtcNow; await dbContext.SaveChangesAsync(cancellationToken); return new(item.Uuid);
    }

    public async Task<IReadOnlyList<TeacherAbsenceResponse>> ListAbsencesAsync(AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var absences = await dbContext.TeacherAbsences.AsNoTracking().Include(item => item.AcademicTerm).Where(item => item.SchoolId == teacher.SchoolId && item.TeacherId == teacher.Id).OrderByDescending(item => item.AbsenceDate).ThenByDescending(item => item.CreatedAt).ToListAsync(cancellationToken);
        return absences.Select(item => new TeacherAbsenceResponse(item.Uuid, item.AcademicTerm.Uuid, item.AbsenceDate, item.Category, item.Reason, item.Status, item.ReviewNote, ToOffset(item.CreatedAt), item.ReviewedAt == null ? null : ToOffset(item.ReviewedAt.Value))).ToArray();
    }

    public async Task<TeacherAbsenceMutationResponse> SubmitAbsenceAsync(AuthenticatedUser user, Guid schoolUuid, SubmitTeacherAbsenceRequest request, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        if (request.AbsenceDate < DateOnly.FromDateTime(DateTime.UtcNow)) throw new AppException("Absence date cannot be in the past.");
        var term = await dbContext.AcademicTerms.Where(item => item.SchoolId == teacher.SchoolId && item.ArchivedAt == null && item.StartsOn <= request.AbsenceDate && item.EndsOn >= request.AbsenceDate).OrderByDescending(item => item.IsActive).ThenBy(item => item.Sequence).FirstOrDefaultAsync(cancellationToken) ?? throw new AppException("Absence date is outside an academic term.");
        var item = new TeacherAbsence { SchoolId = teacher.SchoolId, AcademicTermId = term.Id, TeacherId = teacher.Id, AbsenceDate = request.AbsenceDate, Category = request.Category, Reason = request.Reason.Trim(), SubmittedBy = user.UserId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        dbContext.TeacherAbsences.Add(item); await dbContext.SaveChangesAsync(cancellationToken); return new(item.Uuid, item.Status);
    }

    public async Task<TeacherAbsenceMutationResponse> CancelAbsenceAsync(AuthenticatedUser user, Guid schoolUuid, Guid absenceUuid, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var item = await dbContext.TeacherAbsences.SingleOrDefaultAsync(candidate => candidate.SchoolId == teacher.SchoolId && candidate.TeacherId == teacher.Id && candidate.Uuid == absenceUuid && candidate.Status == "pending", cancellationToken) ?? throw new AppException("Only a pending personal absence can be cancelled.", HttpStatusCode.Conflict);
        item.Status = "cancelled"; item.UpdatedAt = DateTime.UtcNow; await dbContext.SaveChangesAsync(cancellationToken); return new(item.Uuid, item.Status);
    }

    public async Task<IReadOnlyList<EffectiveDailyScheduleResponse>> ListEffectiveDailyScheduleAsync(AuthenticatedUser user, Guid schoolUuid, DateOnly occurrenceDate, CancellationToken cancellationToken)
    {
        var teacher = await RequireTeacherAsync(user, schoolUuid, cancellationToken, false);
        var day = (short)(((int)occurrenceDate.DayOfWeek + 6) % 7 + 1);
        var entries = await dbContext.ScheduleEntries.AsNoTracking().Include(item => item.ScheduleVersion).Include(item => item.Room).Include(item => item.TeachingAssignment).ThenInclude(item => item.Teacher).Include(item => item.TeachingAssignment).ThenInclude(item => item.Subject).Include(item => item.TeachingAssignment).ThenInclude(item => item.Section).Include(item => item.TeachingAssignment).ThenInclude(item => item.LearningGroup).Where(item => item.SchoolId == teacher.SchoolId && item.ScheduleVersion.Status == "published" && item.DayOfWeek == day && dbContext.AcademicTerms.Any(term => term.Id == item.ScheduleVersion.AcademicTermId && term.StartsOn <= occurrenceDate && term.EndsOn >= occurrenceDate) && (item.TeachingAssignment.TeacherId == teacher.Id || dbContext.SubstitutionAssignments.Any(substitution => substitution.SubstituteTeacherId == teacher.Id && substitution.ScheduleException.Status == "approved" && substitution.ScheduleException.OccurrenceDate == occurrenceDate && substitution.ScheduleException.ScheduleEntryId == item.Id))).ToListAsync(cancellationToken);
        var exceptions = await dbContext.ScheduleExceptions.AsNoTracking().Include(item => item.SubstitutionAssignments).Where(item => item.OccurrenceDate == occurrenceDate && (item.Status == "pending" || item.Status == "approved") && entries.Select(entry => entry.Id).Contains(item.ScheduleEntryId)).ToDictionaryAsync(item => item.ScheduleEntryId, cancellationToken);
        return entries.Select(entry =>
        {
            exceptions.TryGetValue(entry.Id, out var exception);
            var original = entry.TeachingAssignment.TeacherId == teacher.Id;
            if (original && exception?.Status == "approved" && exception.ExceptionType == "cancellation") return null;
            var status = original ? exception?.Status == "approved" && exception.ExceptionType == "substitution" ? "substituted_out" : "assigned" : "substituted_in";
            var effectiveName = status == "substituted_out" ? null : FullName(teacher);
            var roomName = exception?.Status == "approved" && exception.ExceptionType == "room_change" ? dbContext.Rooms.Where(room => room.Id == exception.ReplacementRoomId).Select(room => room.Name).FirstOrDefault() ?? entry.Room.Name : entry.Room.Name;
            return new EffectiveDailyScheduleResponse(entry.Uuid, exception?.Uuid, status, entry.TeachingAssignment.Subject.Code, entry.TeachingAssignment.Subject.Name, entry.TeachingAssignment.Section?.Name ?? entry.TeachingAssignment.LearningGroup?.Name ?? "Unknown target", FullName(entry.TeachingAssignment.Teacher), effectiveName, roomName, entry.StartsAtMinute, entry.EndsAtMinute);
        }).OfType<EffectiveDailyScheduleResponse>().ToArray();
    }

    private async Task<Teacher> RequireTeacherAsync(AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken, bool manager)
    {
        var teacher = await dbContext.Teachers.Include(item => item.Department).SingleOrDefaultAsync(item => dbContext.Schools.Any(school => school.Id == item.SchoolId && school.Uuid == schoolUuid && school.Status == "active") && item.AuthUserId == user.UserId && item.IsActive && item.ArchivedAt == null, cancellationToken);
        if (teacher is null) throw new AppException("Linked teacher was not found in this school.", HttpStatusCode.Forbidden);
        var hasAccess = await dbContext.SchoolMemberships.AnyAsync(item => item.SchoolId == teacher.SchoolId && item.User.Uuid == user.UserId && item.Status == "active" && item.MembershipRoles.Any(role => role.Role.Code == "teacher" || role.Role.Code == "school_administrator"), cancellationToken);
        if (!hasAccess) throw new AppException("Teacher portal access is not available for this school.", HttpStatusCode.Forbidden);
        return teacher;
    }

    private async Task<long> RequireManagerSchoolIdAsync(AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken) => await dbContext.SchoolMemberships.Where(item => item.User.Uuid == user.UserId && item.Status == "active" && item.School.Uuid == schoolUuid && item.School.Status == "active" && item.MembershipRoles.Any(role => role.Role.Code == "school_administrator")).Select(item => (long?)item.SchoolId).SingleOrDefaultAsync(cancellationToken) ?? throw new AppException("You are not authorized to manage teacher accounts.", HttpStatusCode.Forbidden);
    private async Task<long> RequireTermIdAsync(long schoolId, Guid termUuid, CancellationToken cancellationToken) => await dbContext.AcademicTerms.Where(item => item.SchoolId == schoolId && item.Uuid == termUuid && item.ArchivedAt == null).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken) ?? throw new AppException("Academic term was not found.");
    private static string FullName(ClassPilot.Api.Features.Teachers.Entities.Teacher teacher) => string.Join(' ', new[] { teacher.FirstName, teacher.MiddleName, teacher.LastName }.Where(value => !string.IsNullOrWhiteSpace(value)));
    private static DateTimeOffset ToOffset(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
