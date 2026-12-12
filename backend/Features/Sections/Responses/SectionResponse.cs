namespace ClassPilot.Api.Features.Sections.Responses;

public sealed record SectionResponse(
    Guid Uuid,
    Guid SchoolUuid,
    Guid SchoolYearUuid,
    string Code,
    string Name,
    Guid GradeLevelUuid,
    short GradeLevel,
    int StudentCount,
    bool IsActive);
