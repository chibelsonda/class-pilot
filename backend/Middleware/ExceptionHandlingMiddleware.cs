using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClassPilot.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            var traceId = context.TraceIdentifier;
            logger.LogError(
                exception,
                "Unhandled API exception. Type: {ExceptionType}, TraceId: {TraceId}",
                exception.GetType().Name,
                traceId);
            var mapped = MapException(exception);
            await WriteErrorAsync(
                context,
                mapped.StatusCode,
                ApiResponse.Fail(
                    mapped.Message,
                    mapped.Errors ?? new ApiError(mapped.Code, traceId)));
        }
    }

    private static (int StatusCode, string Code, string Message, object? Errors) MapException(Exception exception)
    {
        if (exception is DbUpdateException { InnerException: PostgresException databaseException })
            return MapException(databaseException);

        if (exception is AppException appException)
        {
            return ((int)appException.StatusCode, "REQUEST_FAILED", appException.Message, appException.Errors);
        }

        var (statusCode, code, message) = exception switch
        {
            UnauthorizedAccessException =>
                (StatusCodes.Status401Unauthorized, "AUTHENTICATION_REQUIRED", "Authentication is required."),
            PostgresException { SqlState: "42501" } =>
                (StatusCodes.Status403Forbidden, "FORBIDDEN", "You are not authorized to access this resource."),
            PostgresException { SqlState: "23505" } =>
                (StatusCodes.Status409Conflict, "CONFLICT", "The requested change conflicts with existing data."),
            PostgresException { SqlState: "23P01" } =>
                (StatusCodes.Status409Conflict, "RESOURCE_CONFLICT", "The schedule contains overlapping resource bookings."),
            PostgresException { SqlState: "40001" or "40P01" } =>
                (StatusCodes.Status409Conflict, "CONCURRENT_CHANGE", "The data changed during this operation. Refresh and try again."),
            PostgresException { SqlState: "22023" or "22001" } =>
                (StatusCodes.Status400BadRequest, "INVALID_REQUEST", "The request is invalid."),
            _ =>
                (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", "An unexpected error occurred.")
        };

        return (statusCode, code, message, null);
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        int statusCode,
        ApiResponse error)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(error, cancellationToken: context.RequestAborted);
    }
}
