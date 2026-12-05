using System.Net.Http.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class AuthApiBoundaryTests
{
    [Fact]
    public async Task Register_rejects_an_invalid_payload_with_the_standard_error_contract()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email = "not-an-email", password = "short", display_name = string.Empty });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("\"success\":false", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Login_rejects_an_invalid_payload_with_the_standard_error_contract()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = "not-an-email", password = string.Empty });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("\"success\":false", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Refresh_without_a_refresh_cookie_returns_unauthorized()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/api/v1/auth/refresh", content: null);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("\"success\":false", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logout_requires_authentication()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/api/v1/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Forgot_password_returns_the_same_generic_success_contract_for_malformed_email()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/forgot-password",
            new { email = "not-an-email" });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("If an account exists", body, StringComparison.Ordinal);
        Assert.DoesNotContain("not-an-email", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Reset_password_rejects_a_malformed_payload_without_exposing_identifiers()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new { token = "synthetic-token", password = "short", password_confirmation = "short" });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.DoesNotContain("user_id", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("synthetic-token", body, StringComparison.Ordinal);
    }
}
