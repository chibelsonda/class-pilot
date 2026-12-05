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
        return CreatedResponse(session);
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
        return session is null
            ? UnauthorizedResponse<AuthSessionResponse>("The email or password is incorrect.")
            : OkResponse(session);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.AuthRefresh)]
    public async Task<IActionResult> Refresh(
        RefreshTokenRequest request,
        IValidator<RefreshTokenRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var session = await authService.RefreshAsync(request, cancellationToken);
        return session is null
            ? UnauthorizedResponse<AuthSessionResponse>("The refresh token is invalid or expired.")
            : OkResponse(session);
    }

    [Authorize]
    [HttpPost("logout")]
    [EnableRateLimiting(RateLimitPolicies.AuthLogout)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var user = RequireAuthenticatedUser();
        await authService.RevokeAsync(user.UserId, cancellationToken);
        return OkResponse("Signed out successfully.");
    }
}
