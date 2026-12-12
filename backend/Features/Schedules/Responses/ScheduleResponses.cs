using System.Text.Json.Serialization;

namespace ClassPilot.Api.Features.Schedules.Responses;

public sealed record ScheduleVersionResponse(
    Guid VersionUuid, int VersionNumber, string Status, int Revision, int? Seed,
    long EntryCount, DateTimeOffset CreatedAt, DateTimeOffset? PublishedAt,
    bool InputsStale, bool InputsUnverified);

public sealed record ScheduleEntryResponse(
    Guid EntryUuid, Guid AssignmentUuid, short MeetingIndex, Guid TeacherUuid, string TeacherName,
    Guid SubjectUuid, string SubjectCode, string SubjectName, Guid TargetUuid, string TargetName, Guid RoomUuid,
    string RoomName, Guid TimeSlotUuid, short DayOfWeek, short StartsAtMinute, short EndsAtMinute,
    bool IsLocked);

public sealed record ScheduleEntryMutationResponse(
    Guid EntryUuid, int Revision, Guid? OperationUuid = null);

public sealed record ScheduleSwapResponse(
    Guid FirstEntryUuid, Guid SecondEntryUuid, int Revision, Guid OperationUuid);

public sealed record ScheduleRestoreResponse(
    Guid OperationUuid, string OperationType, int Revision, string Direction);

public sealed record ScheduleWorkflowResponse(
    Guid VersionUuid, string Status, int Revision, DateTimeOffset? PublishedAt);

public sealed record ScheduleReviewResponse(
    Guid ReviewUuid, string Action, string? Comment, string ReviewerDisplayName,
    DateTimeOffset CreatedAt);

public sealed record ScheduleEntryEditOptionsResponse(
    [property: JsonPropertyName("time_slots")] IReadOnlyList<ScheduleTimeSlotOption> TimeSlots,
    [property: JsonPropertyName("rooms")] IReadOnlyList<ScheduleRoomOption> Rooms);

public sealed record ScheduleTimeSlotOption(
    [property: JsonPropertyName("uuid")] Guid Uuid,
    [property: JsonPropertyName("day_of_week")] short DayOfWeek,
    [property: JsonPropertyName("starts_at_minute")] short StartsAtMinute,
    [property: JsonPropertyName("ends_at_minute")] short EndsAtMinute,
    [property: JsonPropertyName("label")] string Label);

public sealed record ScheduleRoomOption(
    [property: JsonPropertyName("uuid")] Guid Uuid,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("code")] string Code,
    [property: JsonPropertyName("room_type")] string RoomType,
    [property: JsonPropertyName("capacity")] int Capacity);

public sealed record ScheduleEditHistoryResponse(
    [property: JsonPropertyName("can_undo")] bool CanUndo,
    [property: JsonPropertyName("can_redo")] bool CanRedo,
    [property: JsonPropertyName("operations")] IReadOnlyList<ScheduleEditOperationResponse> Operations);

public sealed record ScheduleEditOperationResponse(
    [property: JsonPropertyName("operation_uuid")] Guid OperationUuid,
    [property: JsonPropertyName("operation_type")] string OperationType,
    [property: JsonPropertyName("entry_count")] int EntryCount,
    [property: JsonPropertyName("is_applied")] bool IsApplied,
    [property: JsonPropertyName("is_superseded")] bool IsSuperseded,
    [property: JsonPropertyName("actor_display_name")] string ActorDisplayName,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt);
