using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Features.Auth.Services;

namespace ClassPilot.Api.Tests.Unit;

public sealed class PasswordResetSecurityTests
{
    [Fact]
    public void Token_hash_is_one_way_and_constant_time_match_accepts_only_the_same_hash()
    {
        const string token = "synthetic-reset-token";
        var hash = PasswordHasher.HashToken(token);

        Assert.NotEqual(token, hash);
        Assert.True(PasswordHasher.TokenHashesMatch(hash, PasswordHasher.HashToken(token)));
        Assert.False(PasswordHasher.TokenHashesMatch(hash, PasswordHasher.HashToken("different-token")));
    }

    [Fact]
    public void Password_reset_limiter_applies_the_budget_to_each_distinct_account_key()
    {
        var limiter = new PasswordResetRateLimiter();
        var first = limiter.TryAcquire(
            ["ip:synthetic", "account:one"],
            1,
            TimeSpan.FromMinutes(1),
            out _);
        var sameAccount = limiter.TryAcquire(
            ["ip:synthetic", "account:one"],
            1,
            TimeSpan.FromMinutes(1),
            out var retryAfter);
        var differentAccount = limiter.TryAcquire(
            ["ip:other-synthetic", "account:two"],
            1,
            TimeSpan.FromMinutes(1),
            out _);

        Assert.True(first);
        Assert.False(sameAccount);
        Assert.True(differentAccount);
        Assert.True(retryAfter > TimeSpan.Zero);
    }
}
