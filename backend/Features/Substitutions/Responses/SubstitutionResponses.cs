namespace ClassPilot.Api.Features.Substitutions.Responses;

public sealed record ManagedTeacherAbsenceResponse(
    Guid AbsenceUuid,
    Guid TeacherUuid,
    string TeacherName,
    Guid AcademicTermUuid,
    string AcademicTermName,
    DateOnly AbsenceDate,
    string Category,
    string Reason,
    string Status,
    string? ReviewNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

public sealed record PublishedEntryForDateResponse(
    Guid EntryUuid,
    Guid TeacherUuid,
    string TeacherName,
    Guid SubjectUuid,
    string SubjectCode,
    string SubjectName,
    Guid TargetUuid,
    string TargetName,
    Guid RoomUuid,
    string RoomName,
    short StartsAtMinute,
    short EndsAtMinute,
    Guid? ApprovedAbsenceUuid,
    Guid? OpenExceptionUuid,
    string? OpenExceptionStatus);

public sealed record SubstituteRecommendationResponse(
    Guid TeacherUuid,
    string TeacherName,
    string? DepartmentName,
    int ProjectedDailyMinutes,
    int MaxDailyMinutes,
    int RecommendationScore);

public sealed record ScheduleExceptionResponse(
    Guid ExceptionUuid,
    DateOnly OccurrenceDate,
    string ExceptionType,
    string Status,
    string SubjectName,
    string TargetName,
    short StartsAtMinute,
    short EndsAtMinute,
    string OriginalTeacherName,
    string? SubstituteTeacherName,
    string OriginalRoomName,
    string? ReplacementRoomName,
    string Reason,
    string? ReviewNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);

public sealed record SubstitutionMutationResponse(Guid ExceptionUuid, string Status);

public sealed record AbsenceReviewResponse(
    Guid AbsenceUuid,
    string Status,
    DateTimeOffset ReviewedAt);

public sealed record ScheduleExceptionReviewResponse(
    Guid ExceptionUuid,
    string Status,
    DateTimeOffset ReviewedAt);
