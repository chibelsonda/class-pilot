namespace ClassPilot.Api.Features.Schools.Responses;

public sealed record SchoolContextResponse(
    Guid SchoolUuid,
    Guid MembershipUuid,
    string Name,
    string? SchoolCode,
    string Timezone,
    IReadOnlyList<string> RoleCodes,
    Guid? SchoolYearUuid,
    string? SchoolYearName,
    Guid? AcademicTermUuid,
    string? AcademicTermName);
