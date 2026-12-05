using ClassPilot.Api.Common.Api;

namespace ClassPilot.Api.Middleware;

public sealed class ApiStatusCodeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);

        if (context.Response.HasStarted || context.Response.ContentLength is not null)
        {
            return;
        }

        if (context.Response.StatusCode is not (StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden))
        {
            return;
        }

        var (code, message) = context.Response.StatusCode == StatusCodes.Status401Unauthorized
            ? ("AUTHENTICATION_REQUIRED", "Authentication is required.")
            : ("FORBIDDEN", "You are not authorized to access this resource.");
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(
            ApiResponse.Fail(message, new ApiError(code, context.TraceIdentifier)),
            cancellationToken: context.RequestAborted);
    }
}
