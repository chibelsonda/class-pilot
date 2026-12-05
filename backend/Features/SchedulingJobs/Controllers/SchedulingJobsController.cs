using System.Text.Json;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.SchedulingJobs.Requests;
using ClassPilot.Api.Features.SchedulingJobs.Responses;
using ClassPilot.Api.Features.SchedulingJobs.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.SchedulingJobs.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SchedulingJobsController(SchedulingJobsService jobsService) : BaseApiController
{
    [HttpGet("academic-terms/{academicTermUuid:guid}/scheduling-problem")]
    [ProducesResponseType<ApiResponse<JsonElement>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSchedulingProblem(
        Guid schoolUuid,
        Guid academicTermUuid,
        [FromQuery] int seed = 2026,
        [FromQuery(Name = "time_limit_ms")] int timeLimitMs = 15000,
        CancellationToken cancellationToken = default)
    {
        var result = await jobsService.GetSchedulingProblemAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, seed, timeLimitMs,
            cancellationToken);
        return OkResponse(result);
    }

    [HttpGet("academic-terms/{academicTermUuid:guid}/generation-jobs")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SchedulingJobResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken = default)
    {
        var result = await jobsService.ListAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("academic-terms/{academicTermUuid:guid}/generation-jobs")]
    [ProducesResponseType<ApiResponse<EnqueuedSchedulingJobResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Enqueue(
        Guid schoolUuid, Guid academicTermUuid, [FromBody] EnqueueSchedulingJobRequest request,
        [FromServices] IValidator<EnqueueSchedulingJobRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await jobsService.EnqueueAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpDelete("generation-jobs/{jobUuid:guid}")]
    [ProducesResponseType<ApiResponse<CancelledSchedulingJobResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Cancel(
        Guid schoolUuid, Guid jobUuid, CancellationToken cancellationToken = default)
    {
        var result = await jobsService.CancelAsync(
            RequireAuthenticatedUser(), schoolUuid, jobUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpGet("generation-jobs/{jobUuid:guid}/preview")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SchedulingJobPreviewResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview(
        Guid schoolUuid, Guid jobUuid, [FromQuery] GenerationPreviewQuery query,
        [FromServices] IValidator<GenerationPreviewQuery> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(query, cancellationToken);
        var result = await jobsService.PreviewAsync(
            RequireAuthenticatedUser(), schoolUuid, jobUuid, query, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("generation-jobs/{jobUuid:guid}/finalize")]
    [ProducesResponseType<ApiResponse<FinalizedSchedulingJobResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Finalize(
        Guid schoolUuid, Guid jobUuid, CancellationToken cancellationToken = default)
    {
        var result = await jobsService.FinalizeAsync(
            RequireAuthenticatedUser(), schoolUuid, jobUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("academic-terms/{academicTermUuid:guid}/browser-draft")]
    [ProducesResponseType<ApiResponse<SavedBrowserScheduleResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveBrowserDraft(
        Guid schoolUuid, Guid academicTermUuid,
        [FromBody] SaveBrowserScheduleRequest request,
        [FromServices] IValidator<SaveBrowserScheduleRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await jobsService.SaveBrowserDraftAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, request, cancellationToken);
        return OkResponse(result);
    }
}
