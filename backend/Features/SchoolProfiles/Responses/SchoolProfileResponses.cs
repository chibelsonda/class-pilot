namespace ClassPilot.Api.Features.SchoolProfiles.Responses;

public sealed record SchoolProfileResponse(
    Guid SchoolUuid,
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
    Guid? LogoAssetUuid,
    IReadOnlyList<short> SupportedGradeLevels,
    string Timezone,
    string Status,
    bool CanManage);

public sealed record SchoolProfileMutationResponse(Guid SchoolUuid);
