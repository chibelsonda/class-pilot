using Microsoft.AspNetCore.Http;

namespace ClassPilot.Api.Features.Media.Requests;

public sealed class MediaUploadRequest
{
    public IFormFile? File { get; init; }
}
