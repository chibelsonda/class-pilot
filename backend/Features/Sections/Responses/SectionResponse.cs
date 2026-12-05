namespace ClassPilot.Api.Features.Sections.Responses;

public sealed record SectionResponse(
    Guid Uuid,
    Guid SchoolUuid,
    Guid SchoolYearUuid,
    string Code,
    string Name,
    short GradeLevel,
    int StudentCount,
    bool IsActive);
