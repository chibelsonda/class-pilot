using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Schedules.Requests;
using ClassPilot.Api.Features.Schedules.Responses;
using ClassPilot.Api.Features.Schedules.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Schedules.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SchedulesController(SchedulesService schedulesService) : BaseApiController
{
    [HttpGet("academic-terms/{academicTermUuid:guid}/schedule-versions")]
    public async Task<IActionResult> ListVersions(
        Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await schedulesService.ListVersionsAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken));

    [HttpGet("schedule-versions/{scheduleVersionUuid:guid}/entries")]
    public async Task<IActionResult> ListEntries(
        Guid schoolUuid, Guid scheduleVersionUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await schedulesService.ListEntriesAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, cancellationToken));

    [HttpGet("schedule-versions/{scheduleVersionUuid:guid}/entries/{entryUuid:guid}/edit-options")]
    public async Task<IActionResult> GetEditOptions(
        Guid schoolUuid, Guid scheduleVersionUuid, Guid entryUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await schedulesService.GetEditOptionsAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, entryUuid, cancellationToken));

    [HttpGet("schedule-versions/{scheduleVersionUuid:guid}/edit-history")]
    public async Task<IActionResult> GetEditHistory(
        Guid schoolUuid, Guid scheduleVersionUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await schedulesService.GetEditHistoryAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, cancellationToken));

    [HttpGet("schedule-versions/{scheduleVersionUuid:guid}/reviews")]
    public async Task<IActionResult> ListReviews(
        Guid schoolUuid, Guid scheduleVersionUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await schedulesService.ListReviewsAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, cancellationToken));

    [HttpPut("schedule-versions/{scheduleVersionUuid:guid}/entries/{entryUuid:guid}")]
    public async Task<IActionResult> UpdateEntry(
        Guid schoolUuid, Guid scheduleVersionUuid, Guid entryUuid,
        [FromBody] UpdateScheduleEntryRequest request,
        [FromServices] IValidator<UpdateScheduleEntryRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await schedulesService.UpdateEntryAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, entryUuid, request, cancellationToken));
    }

    [HttpPost("schedule-versions/{scheduleVersionUuid:guid}/entries/{firstEntryUuid:guid}/swap")]
    public async Task<IActionResult> SwapEntries(
        Guid schoolUuid, Guid scheduleVersionUuid, Guid firstEntryUuid,
        [FromBody] SwapScheduleEntriesRequest request,
        [FromServices] IValidator<SwapScheduleEntriesRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await schedulesService.SwapEntriesAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, firstEntryUuid, request, cancellationToken));
    }

    [HttpPost("schedule-versions/{scheduleVersionUuid:guid}/edit-history/{direction}")]
    public async Task<IActionResult> RestoreEdit(
        Guid schoolUuid, Guid scheduleVersionUuid, string direction,
        [FromBody] RestoreScheduleEditRequest request,
        [FromServices] IValidator<RestoreScheduleEditRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        if (direction is not ("undo" or "redo"))
            return BadRequestResponse("Direction must be undo or redo.");
        return OkResponse(await schedulesService.RestoreEditAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, direction, request, cancellationToken));
    }

    [HttpPost("schedule-versions/{scheduleVersionUuid:guid}/workflow")]
    public async Task<IActionResult> Transition(
        Guid schoolUuid, Guid scheduleVersionUuid,
        [FromBody] TransitionScheduleVersionRequest request,
        [FromServices] IValidator<TransitionScheduleVersionRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await schedulesService.TransitionAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, request, cancellationToken));
    }

    [HttpPost("schedule-versions/{scheduleVersionUuid:guid}/validate-draft")]
    public async Task<IActionResult> ValidateDraft(
        Guid schoolUuid, Guid scheduleVersionUuid,
        [FromBody] ValidateScheduleDraftRequest request,
        [FromServices] IValidator<ValidateScheduleDraftRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await schedulesService.ValidateDraftAsync(
            RequireAuthenticatedUser(), schoolUuid, scheduleVersionUuid, request, cancellationToken));
    }
}
