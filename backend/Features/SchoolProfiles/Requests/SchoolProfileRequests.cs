namespace ClassPilot.Api.Features.SchoolProfiles.Requests;

public sealed record SaveSchoolProfileRequest(
    string Name,
    string? SchoolCode,
    string SchoolType,
    string? Region,
    string? SchoolsDivision,
    string? District,
    string? Address,
    string? SchoolHeadName,
    string? ContactEmail,
    string? ContactPhone,
    short[] SupportedGradeLevels,
    string Timezone);
