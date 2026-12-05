using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Features.SchedulingReadiness.Responses;
using ClassPilot.Api.Features.SchedulingReadiness.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.SchedulingReadiness.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/academic-terms/{academicTermUuid:guid}/scheduling-readiness")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SchedulingReadinessController(SchedulingReadinessService readinessService)
    : BaseApiController
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SchedulingReadinessResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(
        Guid schoolUuid,
        Guid academicTermUuid,
        CancellationToken cancellationToken = default)
    {
        var result = await readinessService.GetAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken);
        return OkResponse(result);
    }
}
