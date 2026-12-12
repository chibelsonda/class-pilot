using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClassPilot.Api.Features.SchedulingJobs.Worker;

public sealed class SchedulingContractException(string message) : Exception(message);

public sealed class SchedulingProblem
{
    [JsonPropertyName("schema_version")] public int SchemaVersion { get; init; }
    [JsonPropertyName("school_uuid")] public Guid SchoolUuid { get; init; }
    [JsonPropertyName("school_year_uuid")] public Guid SchoolYearUuid { get; init; }
    [JsonPropertyName("academic_term_uuid")] public Guid AcademicTermUuid { get; init; }
    [JsonPropertyName("input_revision")] public long? InputRevision { get; init; }
    [JsonPropertyName("seed")] public int Seed { get; init; }
    [JsonPropertyName("time_limit_ms")] public int TimeLimitMs { get; init; }
    [JsonPropertyName("policy")] public SchedulingPolicy Policy { get; init; } = new();
    [JsonPropertyName("teachers")] public List<TeacherSnapshot> Teachers { get; init; } = [];
    [JsonPropertyName("rooms")] public List<RoomSnapshot> Rooms { get; init; } = [];
    [JsonPropertyName("time_slots")] public List<TimeSlotSnapshot> TimeSlots { get; init; } = [];
    [JsonPropertyName("assignments")] public List<AssignmentSnapshot> Assignments { get; init; } = [];
    [JsonPropertyName("locked_entries")] public List<LockedEntrySnapshot> LockedEntries { get; init; } = [];
    [JsonPropertyName("baseline_entries")] public List<BaselineEntrySnapshot> BaselineEntries { get; init; } = [];

    public static SchedulingProblem Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        RejectInternalIdentifiers(document.RootElement, "problem");
        var problem = JsonSerializer.Deserialize<SchedulingProblem>(json, JsonOptions)
            ?? throw new SchedulingContractException("Problem snapshot must be a JSON object.");
        problem.Validate();
        return problem;
    }

    public void Validate()
    {
        if (SchemaVersion != 1) throw new SchedulingContractException("Problem schema version is unsupported.");
        if (SchoolUuid == Guid.Empty || SchoolYearUuid == Guid.Empty || AcademicTermUuid == Guid.Empty)
            throw new SchedulingContractException("Problem tenant UUIDs are required.");
        if (TimeLimitMs is < 1_000 or > 300_000) throw new SchedulingContractException("Problem time limit is invalid.");
        if (Assignments.Count is < 1 or > 10_000) throw new SchedulingContractException("Problem must contain between 1 and 10000 assignments.");
        if (Teachers.Count == 0 || Rooms.Count == 0 || TimeSlots.Count == 0)
            throw new SchedulingContractException("Problem resources are incomplete.");
        Policy.Validate();
        Unique(Teachers.Select(item => item.Uuid), "teachers");
        Unique(Rooms.Select(item => item.Uuid), "rooms");
        Unique(TimeSlots.Select(item => item.Uuid), "time_slots");
        Unique(Assignments.Select(item => item.Uuid), "assignments");
        Unique(LockedEntries.Select(item => item.Uuid), "locked_entries");
        foreach (var teacher in Teachers) teacher.Validate();
        foreach (var room in Rooms) room.Validate();
        foreach (var slot in TimeSlots) slot.Validate();
        foreach (var assignment in Assignments) assignment.Validate();
        foreach (var entry in LockedEntries) entry.Validate();
        foreach (var entry in BaselineEntries) entry.Validate();
        var expected = Assignments.Sum(item => item.MeetingsPerWeek);
        if (expected is < 1 or > 10_000) throw new SchedulingContractException("Problem meeting count is invalid.");
    }

    private static void Unique(IEnumerable<Guid> values, string path)
    {
        var materialized = values.ToArray();
        if (materialized.Any(value => value == Guid.Empty) || materialized.Length != materialized.Distinct().Count())
            throw new SchedulingContractException($"Problem contains invalid or duplicate UUIDs in {path}.");
    }

    private static void RejectInternalIdentifiers(JsonElement value, string path)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in value.EnumerateObject())
            {
                if (property.Name.Equals("id", StringComparison.OrdinalIgnoreCase)
                    || property.Name.EndsWith("_id", StringComparison.OrdinalIgnoreCase))
                    throw new SchedulingContractException($"{path} contains an internal identifier.");
                RejectInternalIdentifiers(property.Value, $"{path}.{property.Name}");
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var child in value.EnumerateArray()) RejectInternalIdentifiers(child, $"{path}[{index++}]");
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = false
    };
}

public sealed class SchedulingPolicy
{
    [JsonPropertyName("optimization_preset")] public string OptimizationPreset { get; init; } = string.Empty;
    [JsonPropertyName("max_consecutive_periods")] public int MaxConsecutivePeriods { get; init; }
    [JsonPropertyName("minimize_teacher_gaps_weight")] public int MinimizeTeacherGapsWeight { get; init; }
    [JsonPropertyName("minimize_section_gaps_weight")] public int MinimizeSectionGapsWeight { get; init; }
    [JsonPropertyName("distribute_subjects_weight")] public int DistributeSubjectsWeight { get; init; }
    [JsonPropertyName("minimize_room_transfers_weight")] public int MinimizeRoomTransfersWeight { get; init; }
    [JsonPropertyName("preferred_periods_weight")] public int PreferredPeriodsWeight { get; init; }
    [JsonPropertyName("reduce_consecutive_weight")] public int ReduceConsecutiveWeight { get; init; }
    [JsonPropertyName("designated_rooms_weight")] public int DesignatedRoomsWeight { get; init; }
    [JsonPropertyName("balance_early_late_weight")] public int BalanceEarlyLateWeight { get; init; }
    [JsonPropertyName("preserve_existing_weight")] public int PreserveExistingWeight { get; init; }

    public void Validate()
    {
        if (!new[] { "balanced", "teacher_friendly", "section_friendly", "room_efficient", "minimal_changes", "custom" }.Contains(OptimizationPreset))
            throw new SchedulingContractException("Problem optimization preset is invalid.");
        if (MaxConsecutivePeriods is < 1 or > 12) throw new SchedulingContractException("Problem consecutive-period limit is invalid.");
        foreach (var weight in new[] { MinimizeTeacherGapsWeight, MinimizeSectionGapsWeight, DistributeSubjectsWeight,
            MinimizeRoomTransfersWeight, PreferredPeriodsWeight, ReduceConsecutiveWeight, DesignatedRoomsWeight,
            BalanceEarlyLateWeight, PreserveExistingWeight })
            if (weight is < 0 or > 100) throw new SchedulingContractException("Problem policy weight is invalid.");
    }
}

public sealed class AvailabilityWindow
{
    [JsonPropertyName("day")] public int Day { get; init; }
    [JsonPropertyName("start_minute")] public int StartMinute { get; init; }
    [JsonPropertyName("end_minute")] public int EndMinute { get; init; }

    public void Validate()
    {
        if (Day is < 1 or > 6 || StartMinute is < 0 or > 1439 || EndMinute is < 1 or > 1440
            || StartMinute % 15 != 0 || EndMinute % 15 != 0 || StartMinute >= EndMinute)
            throw new SchedulingContractException("Problem availability window is invalid.");
    }
}

public sealed class TeacherSnapshot
{
    public Guid Uuid { get; init; }
    [JsonPropertyName("display_name")] public string DisplayName { get; init; } = string.Empty;
    [JsonPropertyName("qualified_subject_uuids")] public List<Guid> QualifiedSubjectUuids { get; init; } = [];
    public List<AvailabilityWindow> Availability { get; init; } = [];
    [JsonPropertyName("preferred_availability")] public List<AvailabilityWindow> PreferredAvailability { get; init; } = [];
    [JsonPropertyName("max_daily_minutes")] public int MaxDailyMinutes { get; init; }
    [JsonPropertyName("max_weekly_minutes")] public int MaxWeeklyMinutes { get; init; }

    public void Validate()
    {
        if (Uuid == Guid.Empty || string.IsNullOrWhiteSpace(DisplayName) || MaxDailyMinutes < 1 || MaxWeeklyMinutes < 1)
            throw new SchedulingContractException("Problem teacher is invalid.");
        foreach (var window in Availability.Concat(PreferredAvailability)) window.Validate();
    }
}

public sealed class RoomSnapshot
{
    public Guid Uuid { get; init; }
    public string Name { get; init; } = string.Empty;
    [JsonPropertyName("room_type")] public string RoomType { get; init; } = string.Empty;
    public int Capacity { get; init; }
    public List<AvailabilityWindow> Availability { get; init; } = [];

    public void Validate()
    {
        if (Uuid == Guid.Empty || string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(RoomType) || Capacity < 1)
            throw new SchedulingContractException("Problem room is invalid.");
        foreach (var window in Availability) window.Validate();
    }
}

public sealed class TimeSlotSnapshot
{
    public Guid Uuid { get; init; }
    [JsonPropertyName("shift_uuid")] public Guid ShiftUuid { get; init; }
    public int Day { get; init; }
    [JsonPropertyName("start_minute")] public int StartMinute { get; init; }
    [JsonPropertyName("end_minute")] public int EndMinute { get; init; }
    [JsonPropertyName("is_instructional")] public bool IsInstructional { get; init; }

    public void Validate()
    {
        if (Uuid == Guid.Empty || ShiftUuid == Guid.Empty || Day is < 1 or > 6 || StartMinute is < 0 or > 1439
            || EndMinute is < 1 or > 1440 || StartMinute % 15 != 0 || EndMinute % 15 != 0 || StartMinute >= EndMinute)
            throw new SchedulingContractException("Problem time slot is invalid.");
    }
}

public sealed class AssignmentSnapshot
{
    public Guid Uuid { get; init; }
    [JsonPropertyName("teacher_uuid")] public Guid TeacherUuid { get; init; }
    [JsonPropertyName("subject_uuid")] public Guid SubjectUuid { get; init; }
    [JsonPropertyName("subject_code")] public string SubjectCode { get; init; } = string.Empty;
    [JsonPropertyName("subject_name")] public string SubjectName { get; init; } = string.Empty;
    [JsonPropertyName("section_uuid")] public Guid SectionUuid { get; init; }
    [JsonPropertyName("section_resource_uuids")] public List<Guid> SectionResourceUuids { get; init; } = [];
    [JsonPropertyName("allowed_time_slot_uuids")] public List<Guid> AllowedTimeSlotUuids { get; init; } = [];
    [JsonPropertyName("section_name")] public string SectionName { get; init; } = string.Empty;
    [JsonPropertyName("student_count")] public int StudentCount { get; init; }
    [JsonPropertyName("required_room_type")] public string? RequiredRoomType { get; init; }
    [JsonPropertyName("preferred_room_uuid")] public Guid? PreferredRoomUuid { get; init; }
    [JsonPropertyName("meetings_per_week")] public int MeetingsPerWeek { get; init; }
    [JsonPropertyName("meeting_duration_minutes")] public int MeetingDurationMinutes { get; init; }
    [JsonPropertyName("consecutive_periods")] public int ConsecutivePeriods { get; init; }

    public void Validate()
    {
        if (Uuid == Guid.Empty || TeacherUuid == Guid.Empty || SubjectUuid == Guid.Empty || SectionUuid == Guid.Empty
            || string.IsNullOrWhiteSpace(SubjectCode) || string.IsNullOrWhiteSpace(SubjectName)
            || string.IsNullOrWhiteSpace(SectionName)
            || SectionResourceUuids.Count == 0 || AllowedTimeSlotUuids.Count == 0 || StudentCount < 1
            || MeetingsPerWeek is < 1 or > 12 || MeetingDurationMinutes is < 15 or > 240
            || MeetingDurationMinutes % 15 != 0 || ConsecutivePeriods is < 1 or > 6)
            throw new SchedulingContractException("Problem assignment is invalid.");
    }
}

public sealed class LockedEntrySnapshot
{
    public Guid Uuid { get; init; }
    [JsonPropertyName("is_locked")] public bool IsLocked => true;
    [JsonPropertyName("assignment_uuid")] public Guid AssignmentUuid { get; init; }
    [JsonPropertyName("meeting_index")] public int MeetingIndex { get; init; }
    [JsonPropertyName("time_slot_uuid")] public Guid TimeSlotUuid { get; init; }
    [JsonPropertyName("room_uuid")] public Guid RoomUuid { get; init; }
    [JsonPropertyName("persisted_is_locked")] public bool PersistedIsLocked { get; init; }

    public void Validate()
    {
        if (Uuid == Guid.Empty || AssignmentUuid == Guid.Empty || MeetingIndex < 0 || TimeSlotUuid == Guid.Empty || RoomUuid == Guid.Empty)
            throw new SchedulingContractException("Problem locked entry is invalid.");
    }
}

public sealed class BaselineEntrySnapshot
{
    [JsonPropertyName("assignment_uuid")] public Guid AssignmentUuid { get; init; }
    [JsonPropertyName("meeting_index")] public int MeetingIndex { get; init; }
    [JsonPropertyName("time_slot_uuid")] public Guid TimeSlotUuid { get; init; }
    [JsonPropertyName("room_uuid")] public Guid RoomUuid { get; init; }

    public void Validate()
    {
        if (AssignmentUuid == Guid.Empty || MeetingIndex < 0 || TimeSlotUuid == Guid.Empty || RoomUuid == Guid.Empty)
            throw new SchedulingContractException("Problem baseline entry is invalid.");
    }
}

public sealed record Meeting(
    Guid AssignmentUuid,
    int MeetingIndex,
    Guid TeacherUuid,
    Guid SubjectUuid,
    IReadOnlyList<Guid> SectionResourceUuids,
    IReadOnlyList<Guid> AllowedTimeSlotUuids,
    int StudentCount,
    string? RequiredRoomType,
    Guid? PreferredRoomUuid,
    int DurationMinutes,
    int ConsecutivePeriods);

public sealed record Candidate(
    Guid TimeSlotUuid,
    IReadOnlyList<Guid> TimeSlotUuids,
    Guid RoomUuid,
    int Day,
    int StartMinute,
    int EndMinute);

public sealed record GeneratedEntry(
    [property: JsonPropertyName("assignment_uuid")] Guid AssignmentUuid,
    [property: JsonPropertyName("meeting_index")] int MeetingIndex,
    [property: JsonPropertyName("room_uuid")] Guid RoomUuid,
    [property: JsonPropertyName("time_slot_uuid")] Guid TimeSlotUuid,
    [property: JsonPropertyName("time_slot_uuids")] IReadOnlyList<Guid> TimeSlotUuids,
    [property: JsonPropertyName("is_locked")] bool IsLocked);

public sealed record SolveResult(string Status, IReadOnlyList<GeneratedEntry> Entries, long ElapsedMs, long ExploredNodes, double? ObjectiveValue);
