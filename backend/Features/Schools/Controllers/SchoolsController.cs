using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Features.Schools.Responses;
using ClassPilot.Api.Features.Schools.Requests;
using ClassPilot.Api.Features.Schools.Services;
using ClassPilot.Api.Common.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Schools.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SchoolsController(SchoolsService schoolsService) : BaseApiController
{
    [HttpPost("onboard")]
    [ProducesResponseType<ApiResponse<SchoolContextResponse>>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Onboard(
        OnboardSchoolRequest request,
        IValidator<OnboardSchoolRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var school = await schoolsService.OnboardAsync(
            RequireAuthenticatedUser(), request, cancellationToken);
        return CreatedResponse(school);
    }

    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SchoolContextResponse>>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> List(
        CancellationToken cancellationToken)
    {
        var user = RequireAuthenticatedUser();
        var schools = await schoolsService.ListMySchoolsAsync(user, cancellationToken);
        return OkResponse(schools);
    }
}
