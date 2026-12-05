using System.Security.Claims;
using ClassPilot.Api.Common.Security;

namespace ClassPilot.Api.Tests.Unit;

public sealed class AuthenticatedUserTests
{
    [Fact]
    public void Creates_a_database_claim_context_without_internal_identifiers()
    {
        var userId = Guid.Parse("10000000-0000-4000-8000-000000000001");
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", userId.ToString()),
            new Claim("email", "admin@example.test"),
            new Claim("role", "authenticated")
        ], "Bearer"));

        var user = AuthenticatedUser.FromPrincipal(principal);

        Assert.NotNull(user);
        Assert.Equal(userId, user!.UserId);
        Assert.Equal("authenticated", user.Role);
        Assert.Contains("\"sub\":\"10000000-0000-4000-8000-000000000001\"", user.ClaimsJson);
        Assert.DoesNotContain("internal", user.ClaimsJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Rejects_a_principal_without_a_uuid_subject()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "not-a-uuid")],
            "Bearer"));

        Assert.Null(AuthenticatedUser.FromPrincipal(principal));
    }

    [Fact]
    public void Rejects_a_service_role_principal()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", "10000000-0000-4000-8000-000000000001"),
            new Claim("role", "service_role")
        ], "Bearer"));

        Assert.Null(AuthenticatedUser.FromPrincipal(principal));
    }
}
