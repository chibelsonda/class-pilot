using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Features.Auth.Requests;
using ClassPilot.Api.Features.Auth.Responses;
using ClassPilot.Api.Features.Auth.Services;
using ClassPilot.Api.Common.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Auth.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    AuthService authService,
    PasswordResetRateLimiter passwordResetRateLimiter) : BaseApiController
{
    private const string RefreshCookieName = "classpilot_refresh";

    [AllowAnonymous]
    [HttpPost("register")]
    [EnableRateLimiting(RateLimitPolicies.AuthRegister)]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        IValidator<RegisterRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var session = await authService.RegisterAsync(request, cancellationToken);
        SetRefreshCookie(session.RefreshToken, session.Session.ExpiresAt);
        return CreatedResponse(session.Session);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.AuthLogin)]
    public async Task<IActionResult> Login(
        LoginRequest request,
        IValidator<LoginRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var session = await authService.LoginAsync(request, cancellationToken);
        if (session is null)
        {
            return UnauthorizedResponse<AuthSessionResponse>("The email or password is incorrect.");
        }

        SetRefreshCookie(session.RefreshToken, session.Session.ExpiresAt);
        return OkResponse(session.Session);
    }

    [AllowAnonymous]
    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimitPolicies.AuthForgotPassword)]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var email = AuthService.NormalizeEmail(request.Email);
        if (!TryAcquireForgotPasswordLimit(email, out var retryAfter))
        {
            return TooManyRequestsResponse(retryAfter);
        }

        await authService.RequestPasswordResetAsync(request.Email, cancellationToken);
        return OkResponse("If an account exists, a password reset link may be sent.");
    }

    [AllowAnonymous]
    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimitPolicies.AuthResetPassword)]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request,
        IValidator<ResetPasswordRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var tokenHash = PasswordHasher.HashToken(request.Token?.Trim() ?? string.Empty);
        if (!passwordResetRateLimiter.TryAcquire(
                [RateLimitKey("reset-ip"), $"reset-token:{tokenHash}"],
                RateLimitPolicies.ResetPasswordAttemptsPerMinute,
                TimeSpan.FromMinutes(1),
                out var retryAfter))
        {
            return TooManyRequestsResponse(retryAfter);
        }

        await authService.ResetPasswordAsync(request, cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
        return OkResponse("Your password has been reset. You can now sign in.");
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.AuthRefresh)]
    public async Task<IActionResult> Refresh(
        CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return UnauthorizedResponse<AuthSessionResponse>("The refresh token is invalid or expired.");
        }

        var session = await authService.RefreshAsync(refreshToken, cancellationToken);
        if (session is null)
        {
            Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
            return UnauthorizedResponse<AuthSessionResponse>("The refresh token is invalid or expired.");
        }

        SetRefreshCookie(session.RefreshToken, session.Session.ExpiresAt);
        return OkResponse(session.Session);
    }

    [Authorize]
    [HttpPost("logout")]
    [EnableRateLimiting(RateLimitPolicies.AuthLogout)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var user = RequireAuthenticatedUser();
        await authService.RevokeAsync(user.UserId, cancellationToken);
        Response.Cookies.Delete(RefreshCookieName, RefreshCookieOptions());
        return OkResponse("Signed out successfully.");
    }

    private void SetRefreshCookie(string refreshToken, DateTime expiresAt) =>
        Response.Cookies.Append(RefreshCookieName, refreshToken, RefreshCookieOptions(expiresAt));

    private bool TryAcquireForgotPasswordLimit(string email, out TimeSpan retryAfter)
    {
        var accountKey = string.IsNullOrWhiteSpace(email)
            ? "forgot-email:invalid"
            : $"forgot-email:{PasswordHasher.HashToken(email)}";
        return passwordResetRateLimiter.TryAcquire(
            [RateLimitKey("forgot-ip"), accountKey],
            RateLimitPolicies.ForgotPasswordAttemptsPerMinute,
            TimeSpan.FromMinutes(1),
            out retryAfter);
    }

    private string RateLimitKey(string suffix)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return $"{ip}:{suffix}";
    }

    private IActionResult TooManyRequestsResponse(TimeSpan retryAfter)
    {
        Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return StatusCode(StatusCodes.Status429TooManyRequests,
            ApiResponse.Fail("Too many requests. Please wait a moment and try again."));
    }

    private CookieOptions RefreshCookieOptions(DateTime? expiresAt = null) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/api/v1/auth",
        IsEssential = true,
        Expires = expiresAt is null ? null : new DateTimeOffset(expiresAt.Value, TimeSpan.Zero),
        MaxAge = expiresAt is null ? null : expiresAt.Value - DateTime.UtcNow
    };
}
