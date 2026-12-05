namespace ClassPilot.Api.Features.SchedulingInputs.Responses;

public sealed record ScheduleShiftResponse(
    Guid Uuid,
    Guid SchoolUuid,
    Guid AcademicTermUuid,
    string Name,
    string Code,
    short StartsAtMinute,
    short EndsAtMinute,
    bool IsActive,
    IReadOnlyList<Guid> SectionUuids,
    IReadOnlyList<string> SectionNames,
    long TimeSlotCount);

public sealed record ScheduleTimeSlotResponse(
    Guid Uuid,
    Guid SchoolUuid,
    Guid ShiftUuid,
    short DayOfWeek,
    short Sequence,
    string Label,
    short StartsAtMinute,
    short EndsAtMinute,
    string SlotType,
    bool IsActive);

public sealed record SchedulingInputMutationResponse(Guid Uuid);

public sealed record TeacherAvailabilityResponse(
    Guid Uuid, Guid SchoolUuid, Guid AcademicTermUuid, Guid TeacherUuid, string TeacherName,
    short DayOfWeek, short StartsAtMinute, short EndsAtMinute, string AvailabilityType, string? Note);

public sealed record TeachingAssignmentResponse(
    Guid Uuid, Guid SchoolUuid, Guid AcademicTermUuid, Guid TeacherUuid, string TeacherName,
    Guid SubjectUuid, string SubjectCode, string SubjectName, string TargetType, Guid TargetUuid,
    string TargetName, short MeetingsPerWeek, int MeetingDurationMinutes,
    int? RequiredInstructionalMinutes, short ConsecutivePeriods, string? RequiredRoomType,
    Guid? PreferredRoomUuid, string? PreferredRoomName, bool IsLocked);

public sealed record TeacherLoadPolicyResponse(
    Guid PolicyUuid, string Code, string Title, bool PolicyApplies, int OrdinaryDailyMinutes,
    int OrdinaryWeeklyMinutes, int OverloadDailyCeilingMinutes, int OverloadWeeklyCeilingMinutes,
    int WorkdayMinutes, int ClassAdvisingDailyMinutes, string SourceReference, string SourceUrl,
    string ImplementationSourceUrl, DateOnly ReviewedOn, DateOnly EffectiveFrom);

public sealed record TeacherLoadLimitsResponse(
    Guid TeacherUuid, int MaxDailyMinutes, int MaxWeeklyMinutes,
    string? OverloadAuthorizationReference, Guid? PolicyUuid, bool PolicyApplies);
