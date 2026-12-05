using System.Net.Http.Json;
using ClassPilot.Api.Common.Constants;

namespace ClassPilot.Api.Tests.Integration;

public sealed class RateLimitTests
{
    [Fact]
    public async Task Login_returns_a_stable_429_response_after_the_login_budget_is_exhausted()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        // The payload is intentionally invalid so the test does not depend on a database,
        // while still exercising the endpoint-specific login policy before model validation.

        for (var attempt = 1; attempt <= RateLimitPolicies.LoginAttemptsPerMinute + 1; attempt++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new { email = "not-an-email", password = string.Empty });

            if (attempt <= RateLimitPolicies.LoginAttemptsPerMinute)
            {
                Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
                continue;
            }

            await AssertRateLimitResponseAsync(response);
        }
    }

    [Fact]
    public async Task Registration_returns_a_stable_429_response_after_the_registration_budget_is_exhausted()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        for (var attempt = 1; attempt <= RateLimitPolicies.RegistrationAttemptsPerMinute + 1; attempt++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/v1/auth/register",
                new { email = "not-an-email", password = "short", display_name = string.Empty });

            if (attempt <= RateLimitPolicies.RegistrationAttemptsPerMinute)
            {
                Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
                continue;
            }

            await AssertRateLimitResponseAsync(response);
        }
    }

    [Fact]
    public async Task Forgot_password_returns_a_stable_429_response_after_the_budget_is_exhausted()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        for (var attempt = 1; attempt <= RateLimitPolicies.ForgotPasswordAttemptsPerMinute + 1; attempt++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/v1/auth/forgot-password",
                new { email = "malformed" });

            if (attempt <= RateLimitPolicies.ForgotPasswordAttemptsPerMinute)
            {
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                continue;
            }

            await AssertRateLimitResponseAsync(response);
        }
    }

    [Fact]
    public async Task Refresh_returns_a_stable_429_response_after_the_refresh_budget_is_exhausted()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        for (var attempt = 1; attempt <= RateLimitPolicies.RefreshAttemptsPerMinute + 1; attempt++)
        {
            using var response = await client.PostAsync("/api/v1/auth/refresh", content: null);

            if (attempt <= RateLimitPolicies.RefreshAttemptsPerMinute)
            {
                Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
                continue;
            }

            await AssertRateLimitResponseAsync(response);
        }
    }

    [Fact]
    public async Task Feature_endpoints_return_a_stable_429_response_after_the_api_budget_is_exhausted()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", "90000000-0000-4000-8000-000000000099");

        for (var attempt = 1; attempt <= RateLimitPolicies.ApiRequestsPerMinute + 1; attempt++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/v1/schools/10000000-0000-4000-8000-000000000099/subjects",
                new { code = string.Empty, name = string.Empty, color = "invalid" });

            if (attempt <= RateLimitPolicies.ApiRequestsPerMinute)
            {
                Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
                continue;
            }

            await AssertRateLimitResponseAsync(response);
        }
    }

    private static async Task AssertRateLimitResponseAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.NotNull(response.Headers.RetryAfter);
        Assert.True(response.Headers.RetryAfter!.Delta > TimeSpan.Zero);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"success\":false", body, StringComparison.Ordinal);
        Assert.Contains("Too many requests", body, StringComparison.Ordinal);
    }
}
