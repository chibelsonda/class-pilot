using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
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
public sealed class AuthController(AuthService authService) : BaseApiController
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
