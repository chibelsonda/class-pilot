using System.Text.Json;

namespace ClassPilot.Api.Features.SchedulingJobs.Responses;

public sealed record EnqueuedSchedulingJobResponse(
    Guid JobUuid, string Status, string SolverKind, DateTimeOffset RequestedAt);

public sealed record SchedulingJobResponse(
    Guid JobUuid,
    string Status,
    string SolverKind,
    int Seed,
    int TimeLimitMs,
    int ExpectedMeetingCount,
    string RegenerationScope,
    Guid? BaselineScheduleVersionUuid,
    Guid? ScopeResourceUuid,
    short AttemptCount,
    string? FailureCode,
    Guid? ScheduleVersionUuid,
    JsonElement ResultMetrics,
    DateTimeOffset? CancelRequestedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset RequestedAt,
    bool InputsStale);

public sealed record CancelledSchedulingJobResponse(
    Guid JobUuid, string Status, DateTimeOffset CancelRequestedAt);

public sealed record FinalizedSchedulingJobResponse(
    Guid JobUuid, string Status, Guid ScheduleVersionUuid, int VersionNumber);

public sealed record SavedBrowserScheduleResponse(
    Guid VersionUuid,
    string Status,
    int VersionNumber,
    int Revision,
    long EntryCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? PublishedAt);

public sealed record SchedulingJobPreviewResponse(
    Guid JobUuid,
    Guid AssignmentUuid,
    int MeetingIndex,
    Guid TeacherUuid,
    string TeacherName,
    Guid SubjectUuid,
    string SubjectCode,
    string SubjectName,
    string TargetType,
    Guid TargetUuid,
    string TargetName,
    Guid RoomUuid,
    string RoomName,
    Guid TimeSlotUuid,
    short DayOfWeek,
    short StartsAtMinute,
    short EndsAtMinute,
    bool IsLocked,
    long TotalCount);
