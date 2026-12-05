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
    public async Task Refresh_rejects_an_empty_token_with_the_standard_error_contract()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/refresh",
            new { refresh_token = string.Empty });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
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
}
