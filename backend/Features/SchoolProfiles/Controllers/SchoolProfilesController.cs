using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.SchoolProfiles.Requests;
using ClassPilot.Api.Features.SchoolProfiles.Responses;
using ClassPilot.Api.Features.SchoolProfiles.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.SchoolProfiles.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/profile")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SchoolProfilesController(SchoolProfilesService profilesService)
    : BaseApiController
{
    [HttpGet]
    public async Task<IActionResult> Get(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await profilesService.GetAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPut]
    public async Task<IActionResult> Save(
        Guid schoolUuid,
        [FromBody] SaveSchoolProfileRequest request,
        [FromServices] IValidator<SaveSchoolProfileRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await profilesService.SaveAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }
}
