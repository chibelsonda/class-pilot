using System.Net;

namespace ClassPilot.Api.Common.Exceptions;

public sealed class RequestValidationException : AppException
{
    public RequestValidationException(IDictionary<string, string[]> errors)
        : this("The request payload is invalid.", errors)
    {
    }

    public RequestValidationException(string message, IDictionary<string, string[]> errors)
        : base(message, HttpStatusCode.UnprocessableEntity, errors)
    {
    }
}
