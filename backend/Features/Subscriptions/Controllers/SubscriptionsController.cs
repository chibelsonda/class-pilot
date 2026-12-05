using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Subscriptions.Requests;
using ClassPilot.Api.Features.Subscriptions.Responses;
using ClassPilot.Api.Features.Subscriptions.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Subscriptions.Controllers;

[ApiController]
[Authorize]
[Route("api/v1")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SubscriptionsController(SubscriptionsService subscriptionsService) : BaseApiController
{
    [HttpGet("subscriptions/plans")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SubscriptionPlanResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListPlans(CancellationToken cancellationToken = default) =>
        OkResponse(await subscriptionsService.ListPlansAsync(
            RequireAuthenticatedUser(), cancellationToken));

    [HttpGet("schools/{schoolUuid:guid}/subscription")]
    [ProducesResponseType<ApiResponse<SchoolSubscriptionResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSubscription(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await subscriptionsService.GetSchoolSubscriptionAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpGet("schools/{schoolUuid:guid}/billing-requests")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<BillingRequestResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListBillingRequests(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await subscriptionsService.ListBillingRequestsAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPost("schools/{schoolUuid:guid}/billing-requests")]
    public async Task<IActionResult> RequestChange(
        Guid schoolUuid, [FromBody] RequestSubscriptionChangeRequest request,
        [FromServices] IValidator<RequestSubscriptionChangeRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await subscriptionsService.RequestChangeAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("schools/{schoolUuid:guid}/billing-requests/{requestUuid:guid}")]
    public async Task<IActionResult> CancelRequest(
        Guid schoolUuid, Guid requestUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await subscriptionsService.CancelRequestAsync(
            RequireAuthenticatedUser(), schoolUuid, requestUuid, cancellationToken));
}
