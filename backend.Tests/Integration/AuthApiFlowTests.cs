using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ClassPilot.Api.Tests.Integration;

public sealed class AuthApiFlowTests
{
    [RequiresPostgresFact]
    public async Task Register_login_refresh_and_logout_follow_the_auth_session_lifecycle()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        var email = $"auth-flow-{Guid.NewGuid():N}@example.test";
        const string password = "TestPassword-2026!";

        using var registerResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { email, password, display_name = "Auth Flow Test" });
        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        using var registerDocument = await ParseAsync(registerResponse);
        var registerData = registerDocument.RootElement.GetProperty("data");
        var user = registerData.GetProperty("user");
        var userUuid = user.GetProperty("uuid").GetGuid();
        Assert.False(user.TryGetProperty("id", out _));
        Assert.NotEqual(Guid.Empty, userUuid);
        Assert.False(string.IsNullOrWhiteSpace(registerData.GetProperty("access_token").GetString()));
        Assert.Contains(registerResponse.Headers.GetValues("Set-Cookie"), cookie =>
            cookie.Contains("classpilot_refresh=", StringComparison.Ordinal)
            && cookie.Contains("HttpOnly", StringComparison.OrdinalIgnoreCase));

        using var loginResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { email = email.ToUpperInvariant(), password });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        using var loginDocument = await ParseAsync(loginResponse);
        var loginData = loginDocument.RootElement.GetProperty("data");
        Assert.False(loginData.TryGetProperty("refresh_token", out _));

        using var refreshResponse = await client.PostAsync("/api/v1/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        using var refreshDocument = await ParseAsync(refreshResponse);
        var refreshedData = refreshDocument.RootElement.GetProperty("data");
        Assert.False(refreshedData.TryGetProperty("refresh_token", out _));

        client.DefaultRequestHeaders.Add("X-Test-User-Id", userUuid.ToString());
        using var logoutResponse = await client.PostAsync("/api/v1/auth/logout", content: null);
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        using var revokedRefreshResponse = await client.PostAsync("/api/v1/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, revokedRefreshResponse.StatusCode);
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
