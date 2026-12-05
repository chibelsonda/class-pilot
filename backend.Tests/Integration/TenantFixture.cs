using ClassPilot.Api.Common.Security;

namespace ClassPilot.Api.Tests.Integration;

public sealed record TenantFixture(
    string ConnectionString,
    Guid TenantAUserId,
    Guid TenantASchoolUuid,
    Guid TenantBUserId,
    Guid TenantBSchoolUuid)
{
    public static IReadOnlyList<string> RequiredEnvironmentVariables { get; } =
    [
        "CLASSPILOT_TEST_CONNECTION_STRING",
        "CLASSPILOT_TEST_TENANT_A_USER_ID",
        "CLASSPILOT_TEST_TENANT_A_SCHOOL_UUID",
        "CLASSPILOT_TEST_TENANT_B_USER_ID",
        "CLASSPILOT_TEST_TENANT_B_SCHOOL_UUID"
    ];

    public AuthenticatedUser TenantAUser => CreateUser(TenantAUserId);
    public AuthenticatedUser TenantBUser => CreateUser(TenantBUserId);

    public static bool TryCreate(out TenantFixture? fixture, out string reason)
    {
        var missing = RequiredEnvironmentVariables
            .Where(variable => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable)))
            .ToArray();
        if (missing.Length > 0)
        {
            fixture = null;
            reason = $"Set the migrated tenant fixture variables: {string.Join(", ", missing)}.";
            return false;
        }

        var values = RequiredEnvironmentVariables.ToDictionary(
            variable => variable,
            variable => Environment.GetEnvironmentVariable(variable)!);
        if (!TryParseGuid(values["CLASSPILOT_TEST_TENANT_A_USER_ID"], out var tenantAUserId)
            || !TryParseGuid(values["CLASSPILOT_TEST_TENANT_A_SCHOOL_UUID"], out var tenantASchoolUuid)
            || !TryParseGuid(values["CLASSPILOT_TEST_TENANT_B_USER_ID"], out var tenantBUserId)
            || !TryParseGuid(values["CLASSPILOT_TEST_TENANT_B_SCHOOL_UUID"], out var tenantBSchoolUuid))
        {
            fixture = null;
            reason = "The tenant fixture user and school variables must contain valid UUIDs.";
            return false;
        }

        fixture = new TenantFixture(
            values["CLASSPILOT_TEST_CONNECTION_STRING"],
            tenantAUserId,
            tenantASchoolUuid,
            tenantBUserId,
            tenantBSchoolUuid);
        reason = string.Empty;
        return true;
    }

    public static TenantFixture Load() =>
        TryCreate(out var fixture, out var reason)
            ? fixture!
            : throw new InvalidOperationException(reason);

    private static AuthenticatedUser CreateUser(Guid userId) => new(
        userId,
        $"{{\"sub\":\"{userId}\",\"role\":\"authenticated\"}}",
        "authenticated");

    private static bool TryParseGuid(string value, out Guid result) =>
        Guid.TryParse(value, out result);
}
