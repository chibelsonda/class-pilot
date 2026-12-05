using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Features.Media.Responses;
using ClassPilot.Api.Features.Media.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Media.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/media")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class MediaController(MediaService mediaService) : BaseApiController
{
    [HttpGet("{assetUuid:guid}")]
    public async Task<IActionResult> Get(
        Guid schoolUuid,
        Guid assetUuid,
        CancellationToken cancellationToken = default)
    {
        var media = await mediaService.OpenAsync(
            RequireAuthenticatedUser(), schoolUuid, assetUuid, cancellationToken);
        return File(media.Content, media.ContentType, enableRangeProcessing: true);
    }

    [HttpPost("profile/logo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(2 * 1024 * 1024 + 64 * 1024)]
    public async Task<IActionResult> UploadSchoolLogo(
        Guid schoolUuid,
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken = default)
    {
        var result = await mediaService.UploadSchoolLogoAsync(
            RequireAuthenticatedUser(), schoolUuid, file, cancellationToken);
        return OkResponse(result);
    }

    [HttpDelete("profile/logo")]
    public async Task<IActionResult> DeleteSchoolLogo(
        Guid schoolUuid,
        CancellationToken cancellationToken = default)
    {
        await mediaService.DeleteSchoolLogoAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken);
        return EmptyOkResponse("School logo removed.");
    }

    [HttpPost("teachers/{teacherUuid:guid}/photo")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(2 * 1024 * 1024 + 64 * 1024)]
    public async Task<IActionResult> UploadTeacherPhoto(
        Guid schoolUuid,
        Guid teacherUuid,
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken = default)
    {
        var result = await mediaService.UploadTeacherPhotoAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, file, cancellationToken);
        return OkResponse(result);
    }

    [HttpDelete("teachers/{teacherUuid:guid}/photo")]
    public async Task<IActionResult> DeleteTeacherPhoto(
        Guid schoolUuid,
        Guid teacherUuid,
        CancellationToken cancellationToken = default)
    {
        await mediaService.DeleteTeacherPhotoAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, cancellationToken);
        return EmptyOkResponse("Teacher photo removed.");
    }
}
