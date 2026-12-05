using ClassPilot.Api.Common.Security;
using Microsoft.AspNetCore.Mvc;

namespace ClassPilot.Api.Common.Api;

[ApiController]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected CancellationToken RequestCancellation => HttpContext.RequestAborted;

    protected AuthenticatedUser RequireAuthenticatedUser() => User.RequireAuthenticatedUser();

    protected IActionResult OkResponse<T>(T data, string? message = null, object? meta = null) =>
        Ok(ApiResponse<T>.Ok(data, message, meta));

    protected IActionResult CreatedResponse<T>(T data, string? message = null) =>
        StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(data, message));

    protected IActionResult NotFoundResponse<T>(string message) =>
        NotFound(ApiResponse<T>.Fail(message));

    protected IActionResult UnauthorizedResponse<T>(string message) =>
        Unauthorized(ApiResponse<T>.Fail(message));

    protected IActionResult ForbiddenResponse<T>(string message) =>
        StatusCode(StatusCodes.Status403Forbidden, ApiResponse<T>.Fail(message));

    protected IActionResult BadRequestResponse(string message) =>
        BadRequest(ApiResponse.Fail(message));

    protected IActionResult OkResponse(string? message = null) => Ok(ApiResponse.Ok(message));

    protected IActionResult EmptyOkResponse(string? message = null) =>
        Ok(ApiResponse<object>.Ok(new { }, message));
}
