using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Substitutions.Requests;
using ClassPilot.Api.Features.Substitutions.Responses;
using ClassPilot.Api.Features.Substitutions.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Substitutions.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/substitutions")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SubstitutionsController(SubstitutionsService substitutionsService)
    : BaseApiController
{
    [HttpGet("absences")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ManagedTeacherAbsenceResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAbsences(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await substitutionsService.ListAbsencesForReviewAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPut("absences/{absenceUuid:guid}/review")]
    [ProducesResponseType<ApiResponse<AbsenceReviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewAbsence(
        Guid schoolUuid,
        Guid absenceUuid,
        [FromBody] ReviewTeacherAbsenceRequest request,
        [FromServices] IValidator<ReviewTeacherAbsenceRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await substitutionsService.ReviewAbsenceAsync(
            RequireAuthenticatedUser(), schoolUuid, absenceUuid, request, cancellationToken));
    }

    [HttpGet("entries")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<PublishedEntryForDateResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListEntries(
        Guid schoolUuid,
        [FromQuery(Name = "occurrence_date")] DateOnly occurrenceDate,
        CancellationToken cancellationToken = default) =>
        OkResponse(await substitutionsService.ListPublishedEntriesForDateAsync(
            RequireAuthenticatedUser(), schoolUuid, occurrenceDate, cancellationToken));

    [HttpGet("entries/{entryUuid:guid}/recommendations")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SubstituteRecommendationResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RecommendSubstitutes(
        Guid schoolUuid,
        Guid entryUuid,
        [FromQuery(Name = "occurrence_date")] DateOnly occurrenceDate,
        CancellationToken cancellationToken = default) =>
        OkResponse(await substitutionsService.RecommendSubstitutesAsync(
            RequireAuthenticatedUser(), schoolUuid, entryUuid, occurrenceDate, cancellationToken));

    [HttpGet("exceptions")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ScheduleExceptionResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListExceptions(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await substitutionsService.ListExceptionsAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPost("exceptions")]
    [ProducesResponseType<ApiResponse<SubstitutionMutationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveException(
        Guid schoolUuid,
        [FromBody] SaveScheduleExceptionRequest request,
        [FromServices] IValidator<SaveScheduleExceptionRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await substitutionsService.SaveExceptionAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpPut("exceptions/{exceptionUuid:guid}/review")]
    [ProducesResponseType<ApiResponse<ScheduleExceptionReviewResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ReviewException(
        Guid schoolUuid,
        Guid exceptionUuid,
        [FromBody] ReviewScheduleExceptionRequest request,
        [FromServices] IValidator<ReviewScheduleExceptionRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await substitutionsService.ReviewExceptionAsync(
            RequireAuthenticatedUser(), schoolUuid, exceptionUuid, request, cancellationToken));
    }
}
