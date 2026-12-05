using System.Text.Json.Serialization;

namespace ClassPilot.Api.Common.Api;

public class ApiResponse
{
    public bool Success { get; init; }
    public string? Message { get; init; }

    // Keep the envelope shape stable for nullable success payloads. In particular,
    // platform context returns data: null for authenticated non-platform users.
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public object? Data { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Meta { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Errors { get; init; }

    public static ApiResponse Ok(string? message = null) => new()
    {
        Success = true,
        Message = message
    };

    public static ApiResponse Fail(string message, object? errors = null) => new()
    {
        Success = false,
        Message = message,
        Errors = errors
    };
}

public sealed class ApiResponse<T> : ApiResponse
{
    public static ApiResponse<T> Ok(T data, string? message = null, object? meta = null) => new()
    {
        Success = true,
        Message = message,
        Data = data,
        Meta = meta
    };

    public static new ApiResponse<T> Fail(string message, object? errors = null) => new()
    {
        Success = false,
        Message = message,
        Errors = errors
    };
}

public sealed record ApiError(string Code, string TraceId);
