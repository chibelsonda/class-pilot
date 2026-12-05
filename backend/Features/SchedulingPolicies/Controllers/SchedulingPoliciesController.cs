using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.SchedulingPolicies.Requests;
using ClassPilot.Api.Features.SchedulingPolicies.Responses;
using ClassPilot.Api.Features.SchedulingPolicies.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.SchedulingPolicies.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SchedulingPoliciesController(SchedulingPoliciesService policiesService)
    : BaseApiController
{
    [HttpGet("academic-terms/{academicTermUuid:guid}/scheduling-policies")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SchedulingPolicyResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken = default)
    {
        var result = await policiesService.ListAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("scheduling-policies")]
    public Task<IActionResult> Create(
        Guid schoolUuid, [FromBody] SaveSchedulingPolicyRequest request,
        [FromServices] IValidator<SaveSchedulingPolicyRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, null, request, validator, cancellationToken);

    [HttpPut("scheduling-policies/{policyUuid:guid}")]
    public Task<IActionResult> Update(
        Guid schoolUuid, Guid policyUuid, [FromBody] SaveSchedulingPolicyRequest request,
        [FromServices] IValidator<SaveSchedulingPolicyRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, policyUuid, request, validator, cancellationToken);

    [HttpDelete("scheduling-policies/{policyUuid:guid}")]
    public async Task<IActionResult> Archive(
        Guid schoolUuid, Guid policyUuid, CancellationToken cancellationToken = default)
    {
        await policiesService.ArchiveAsync(
            RequireAuthenticatedUser(), schoolUuid, policyUuid, cancellationToken);
        return EmptyOkResponse("Scheduling policy archived.");
    }

    [HttpPut("academic-terms/{academicTermUuid:guid}/scheduling-policies/{policyUuid:guid}")]
    public async Task<IActionResult> Assign(
        Guid schoolUuid, Guid academicTermUuid, Guid policyUuid,
        CancellationToken cancellationToken = default)
    {
        await policiesService.AssignAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, policyUuid, cancellationToken);
        return EmptyOkResponse("Scheduling policy assigned.");
    }

    private async Task<IActionResult> Save(
        Guid schoolUuid, Guid? policyUuid, SaveSchedulingPolicyRequest request,
        IValidator<SaveSchedulingPolicyRequest> validator, CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var uuid = await policiesService.SaveAsync(
            RequireAuthenticatedUser(), schoolUuid, policyUuid, request, cancellationToken);
        return OkResponse(new SchedulingPolicyMutationResponse(uuid));
    }
}
