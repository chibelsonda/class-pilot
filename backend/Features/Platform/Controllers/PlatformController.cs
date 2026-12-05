using System.ComponentModel.DataAnnotations;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Platform.Requests;
using ClassPilot.Api.Features.Platform.Responses;
using ClassPilot.Api.Features.Platform.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Platform.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/platform")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class PlatformController(PlatformService platformService) : BaseApiController
{
    [HttpGet("context")]
    public async Task<IActionResult> GetContext(CancellationToken cancellationToken = default)
    {
        // Keep the nullable context in the generic overload. Without the explicit type,
        // a non-platform administrator resolves to the string-message overload and the
        // response is serialized as `{ success: true }` without a `data` property.
        var context = await platformService.GetContextAsync(RequireAuthenticatedUser(), cancellationToken);
        return OkResponse<PlatformContextResponse?>(context);
    }

    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(CancellationToken cancellationToken = default) =>
        OkResponse(await platformService.GetOverviewAsync(RequireAuthenticatedUser(), cancellationToken));

    [HttpGet("schools")]
    public async Task<IActionResult> ListSchools(
        [FromQuery] string? search = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "page_size"), Range(1, 100)] int pageSize = 100,
        CancellationToken cancellationToken = default) =>
        OkResponse(await platformService.ListSchoolsAsync(
            RequireAuthenticatedUser(), search, page, pageSize, cancellationToken));

    [HttpPatch("schools/{schoolUuid:guid}/status")]
    public async Task<IActionResult> UpdateSchoolStatus(
        Guid schoolUuid,
        [FromBody] UpdatePlatformSchoolStatusRequest request,
        [FromServices] IValidator<UpdatePlatformSchoolStatusRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await platformService.UpdateSchoolStatusAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpGet("subscription-plans")]
    public async Task<IActionResult> ListPlans(CancellationToken cancellationToken = default) =>
        OkResponse(await platformService.ListPlansAsync(RequireAuthenticatedUser(), cancellationToken));

    [HttpPut("subscription-plans")]
    public async Task<IActionResult> SavePlan(
        [FromBody] SavePlatformSubscriptionPlanRequest request,
        [FromServices] IValidator<SavePlatformSubscriptionPlanRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await platformService.SavePlanAsync(
            RequireAuthenticatedUser(), request, cancellationToken));
    }

    [HttpGet("billing-requests")]
    public async Task<IActionResult> ListBillingRequests(
        [FromQuery] string status = "pending",
        [FromQuery, Range(1, 200)] int limit = 200,
        CancellationToken cancellationToken = default) =>
        OkResponse(await platformService.ListBillingRequestsAsync(
            RequireAuthenticatedUser(), status, limit, cancellationToken));

    [HttpPost("billing-requests/{requestUuid:guid}/review")]
    public async Task<IActionResult> ReviewBillingRequest(
        Guid requestUuid,
        [FromBody] ReviewPlatformBillingRequest request,
        [FromServices] IValidator<ReviewPlatformBillingRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await platformService.ReviewBillingRequestAsync(
            RequireAuthenticatedUser(), requestUuid, request, cancellationToken));
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> ListAuditLogs(
        [FromQuery] string? action = null,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "page_size"), Range(1, 100)] int pageSize = 100,
        CancellationToken cancellationToken = default) =>
        OkResponse(await platformService.ListAuditLogsAsync(
            RequireAuthenticatedUser(), action, page, pageSize, cancellationToken));

    [HttpGet("curriculum-reviews")]
    public async Task<IActionResult> ListCurriculumReviews(
        [FromQuery] string status = "pending_review",
        [FromQuery, Range(1, 200)] int limit = 200,
        CancellationToken cancellationToken = default) =>
        OkResponse(await platformService.ListCurriculumReviewsAsync(
            RequireAuthenticatedUser(), status, limit, cancellationToken));

    [HttpPost("curriculum-reviews/{versionUuid:guid}/review")]
    public async Task<IActionResult> ReviewCurriculum(
        Guid versionUuid,
        [FromBody] ReviewPlatformCurriculumRequest request,
        [FromServices] IValidator<ReviewPlatformCurriculumRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await platformService.ReviewCurriculumAsync(
            RequireAuthenticatedUser(), versionUuid, request, cancellationToken));
    }
}
