using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.TeacherPortal.Requests;
using ClassPilot.Api.Features.TeacherPortal.Responses;
using ClassPilot.Api.Features.TeacherPortal.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.TeacherPortal.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/teacher-portal")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class TeacherPortalController(TeacherPortalService teacherPortalService)
    : BaseApiController
{
    [HttpGet("account-links/{teacherUuid:guid}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeacherAccountLinkOptionResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAccountLinkOptions(
        Guid schoolUuid,
        Guid teacherUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.ListAccountLinkOptionsAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, cancellationToken));

    [HttpPut("account-links/{teacherUuid:guid}")]
    [ProducesResponseType<ApiResponse<TeacherAccountLinkResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SetAccountLink(
        Guid schoolUuid,
        Guid teacherUuid,
        [FromBody] SetTeacherAccountLinkRequest request,
        [FromServices] IValidator<SetTeacherAccountLinkRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await teacherPortalService.SetAccountLinkAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, request, cancellationToken));
    }

    [HttpGet("context")]
    [ProducesResponseType<ApiResponse<TeacherPortalContextResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetContext(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.GetContextAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpGet("schedule")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeacherPortalScheduleEntryResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListSchedule(
        Guid schoolUuid,
        [FromQuery(Name = "academic_term_uuid")] Guid academicTermUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.ListPublishedScheduleAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken));

    [HttpGet("availability")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeacherPortalAvailabilityResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAvailability(
        Guid schoolUuid,
        [FromQuery(Name = "academic_term_uuid")] Guid academicTermUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.ListAvailabilityAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken));

    [HttpPut("availability")]
    [ProducesResponseType<ApiResponse<TeacherPortalAvailabilityMutationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveAvailability(
        Guid schoolUuid,
        [FromBody] SaveTeacherAvailabilityRequest request,
        [FromServices] IValidator<SaveTeacherAvailabilityRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await teacherPortalService.SaveAvailabilityAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("availability/{availabilityUuid:guid}")]
    [ProducesResponseType<ApiResponse<TeacherPortalAvailabilityMutationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ArchiveAvailability(
        Guid schoolUuid,
        Guid availabilityUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.ArchiveAvailabilityAsync(
            RequireAuthenticatedUser(), schoolUuid, availabilityUuid, cancellationToken));

    [HttpGet("absences")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeacherAbsenceResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAbsences(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.ListAbsencesAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPost("absences")]
    [ProducesResponseType<ApiResponse<TeacherAbsenceMutationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SubmitAbsence(
        Guid schoolUuid,
        [FromBody] SubmitTeacherAbsenceRequest request,
        [FromServices] IValidator<SubmitTeacherAbsenceRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await teacherPortalService.SubmitAbsenceAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("absences/{absenceUuid:guid}")]
    [ProducesResponseType<ApiResponse<TeacherAbsenceMutationResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> CancelAbsence(
        Guid schoolUuid,
        Guid absenceUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.CancelAbsenceAsync(
            RequireAuthenticatedUser(), schoolUuid, absenceUuid, cancellationToken));

    [HttpGet("daily-schedule")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<EffectiveDailyScheduleResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListDailySchedule(
        Guid schoolUuid,
        [FromQuery(Name = "occurrence_date")] DateOnly occurrenceDate,
        CancellationToken cancellationToken = default) =>
        OkResponse(await teacherPortalService.ListEffectiveDailyScheduleAsync(
            RequireAuthenticatedUser(), schoolUuid, occurrenceDate, cancellationToken));
}
