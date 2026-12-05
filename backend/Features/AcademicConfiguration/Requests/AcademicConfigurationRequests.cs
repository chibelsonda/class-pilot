namespace ClassPilot.Api.Features.AcademicConfiguration.Requests;

public sealed record SaveGradeLevelRequest(
    Guid? GradeLevelUuid, short GradeNumber, string Label, string Stage);

public sealed record SaveCurriculumRequest(
    Guid? CurriculumUuid,
    Guid? VersionUuid,
    string Name,
    string? Description,
    string VersionLabel,
    DateOnly? EffectiveFrom,
    DateOnly? EffectiveTo,
    string VerificationStatus,
    string? PolicyReference,
    bool VersionIsActive);

public sealed record SaveCurriculumRequirementRequest(
    Guid? RequirementUuid,
    Guid VersionUuid,
    Guid SubjectUuid,
    Guid GradeLevelUuid,
    int RequiredInstructionalMinutes,
    short MeetingsPerWeek,
    int MeetingDurationMinutes,
    short ConsecutivePeriods,
    string? RequiredRoomType);

public sealed record SaveLearningGroupRequest(
    Guid? LearningGroupUuid,
    Guid SchoolYearUuid,
    Guid? AcademicTermUuid,
    string Name,
    string Code,
    string GroupType,
    Guid[] SectionUuids);
