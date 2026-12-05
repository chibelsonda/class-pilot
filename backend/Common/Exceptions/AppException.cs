using System.Net;

namespace ClassPilot.Api.Common.Exceptions;

public class AppException(
    string message,
    HttpStatusCode statusCode = HttpStatusCode.BadRequest,
    IDictionary<string, string[]>? errors = null) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public IDictionary<string, string[]>? Errors { get; } = errors;
}
