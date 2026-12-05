using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Features.Dashboard.Responses;
using ClassPilot.Api.Features.Dashboard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Dashboard.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/dashboard")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class DashboardController(DashboardService dashboardService) : BaseApiController
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<DashboardSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiResponse>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSummary(
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var user = RequireAuthenticatedUser();
        var summary = await dashboardService.GetSummaryAsync(user, schoolUuid, cancellationToken);
        return OkResponse(summary);
    }
}
