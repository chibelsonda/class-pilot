namespace ClassPilot.Api.Features.AcademicConfiguration.Responses;

public sealed record GradeLevelResponse(
    Guid Uuid, Guid SchoolUuid, short GradeNumber, string Label, string Stage,
    bool IsActive, DateTimeOffset? ArchivedAt);

public sealed record CurriculumResponse(
    Guid CurriculumUuid, Guid SchoolUuid, string Name, string? Description,
    bool CurriculumIsActive, DateTimeOffset? ArchivedAt, Guid VersionUuid,
    string VersionLabel, DateOnly? EffectiveFrom, DateOnly? EffectiveTo,
    string VerificationStatus, string? PolicyReference, bool VersionIsActive,
    long RequirementCount);

public sealed record CurriculumRequirementResponse(
    Guid Uuid, Guid SchoolUuid, Guid VersionUuid, Guid SubjectUuid, string SubjectCode,
    string SubjectName, Guid GradeLevelUuid, short GradeNumber,
    int RequiredInstructionalMinutes, short MeetingsPerWeek, int MeetingDurationMinutes,
    short ConsecutivePeriods, string? RequiredRoomType);

public sealed record LearningGroupResponse(
    Guid Uuid, Guid SchoolUuid, Guid SchoolYearUuid, Guid? AcademicTermUuid,
    string Name, string Code, string GroupType, bool IsActive,
    IReadOnlyList<Guid> SectionUuids, IReadOnlyList<string> SectionNames);

public sealed record UuidMutationResponse(Guid Uuid);

public sealed record ArchiveResponse(Guid Uuid, DateTimeOffset ArchivedAt);
