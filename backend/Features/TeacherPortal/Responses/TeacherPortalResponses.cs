namespace ClassPilot.Api.Features.TeacherPortal.Responses;

public sealed record TeacherAccountLinkOptionResponse(
    Guid MembershipUuid,
    string DisplayName,
    string Email,
    bool IsLinkedToTeacher,
    Guid? LinkedTeacherUuid,
    string? LinkedTeacherName);

public sealed record TeacherAccountLinkResponse(
    Guid TeacherUuid,
    Guid? MembershipUuid,
    string? DisplayName,
    string? Email);

public sealed record TeacherPortalContextResponse(
    Guid TeacherUuid,
    string TeacherName,
    string? EmployeeNumber,
    string? DepartmentName,
    int MaxDailyMinutes,
    int MaxWeeklyMinutes,
    Guid? AcademicTermUuid,
    string? AcademicTermName,
    Guid? ScheduleVersionUuid,
    int? VersionNumber,
    DateTimeOffset? PublishedAt,
    long WeeklyMinutes,
    long SubjectCount,
    long TargetCount);

public sealed record TeacherPortalScheduleEntryResponse(
    Guid EntryUuid,
    Guid AssignmentUuid,
    short MeetingIndex,
    Guid SubjectUuid,
    string SubjectCode,
    string SubjectName,
    Guid TargetUuid,
    string TargetName,
    Guid RoomUuid,
    string RoomName,
    Guid TimeSlotUuid,
    short DayOfWeek,
    short StartsAtMinute,
    short EndsAtMinute);

public sealed record TeacherPortalAvailabilityResponse(
    Guid AvailabilityUuid,
    short DayOfWeek,
    short StartsAtMinute,
    short EndsAtMinute,
    string AvailabilityType,
    string? Note);

public sealed record TeacherPortalAvailabilityMutationResponse(Guid AvailabilityUuid);

public sealed record TeacherAbsenceResponse(
    Guid AbsenceUuid,
    Guid AcademicTermUuid,
    DateOnly AbsenceDate,
    string Category,
    string Reason,
    string Status,
    string? ReviewNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

public sealed record TeacherAbsenceMutationResponse(Guid AbsenceUuid, string Status);

public sealed record EffectiveDailyScheduleResponse(
    Guid EntryUuid,
    Guid? ExceptionUuid,
    string AssignmentStatus,
    string SubjectCode,
    string SubjectName,
    string TargetName,
    string OriginalTeacherName,
    string? EffectiveTeacherName,
    string RoomName,
    short StartsAtMinute,
    short EndsAtMinute);
