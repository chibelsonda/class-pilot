using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.AcademicPeriods.Requests;
using ClassPilot.Api.Features.AcademicPeriods.Responses;
using ClassPilot.Api.Features.AcademicPeriods.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.AcademicPeriods.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class AcademicPeriodsController(AcademicPeriodsService periodsService)
    : BaseApiController
{
    [HttpGet("school-years")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<SchoolYearResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListSchoolYears(
        Guid schoolUuid,
        CancellationToken cancellationToken = default)
    {
        var result = await periodsService.ListSchoolYearsAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("school-years")]
    [ProducesResponseType<ApiResponse<SchoolYearResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveSchoolYear(
        Guid schoolUuid,
        [FromBody] SaveSchoolYearRequest request,
        [FromServices] IValidator<SaveSchoolYearRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await periodsService.SaveSchoolYearAsync(
            RequireAuthenticatedUser(), schoolUuid, null, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpPut("school-years/{schoolYearUuid:guid}")]
    [ProducesResponseType<ApiResponse<SchoolYearResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveSchoolYear(
        Guid schoolUuid,
        Guid schoolYearUuid,
        [FromBody] SaveSchoolYearRequest request,
        [FromServices] IValidator<SaveSchoolYearRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await periodsService.SaveSchoolYearAsync(
            RequireAuthenticatedUser(), schoolUuid, schoolYearUuid, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpDelete("school-years/{schoolYearUuid:guid}")]
    public async Task<IActionResult> ArchiveSchoolYear(
        Guid schoolUuid,
        Guid schoolYearUuid,
        CancellationToken cancellationToken = default)
    {
        await periodsService.ArchiveSchoolYearAsync(
            RequireAuthenticatedUser(), schoolUuid, schoolYearUuid, cancellationToken);
        return EmptyOkResponse("School year archived.");
    }

    [HttpGet("academic-terms")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<AcademicTermResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAcademicTerms(
        Guid schoolUuid,
        [FromQuery(Name = "school_year_uuid")] Guid schoolYearUuid,
        CancellationToken cancellationToken = default)
    {
        var result = await periodsService.ListAcademicTermsAsync(
            RequireAuthenticatedUser(), schoolUuid, schoolYearUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("academic-terms")]
    [ProducesResponseType<ApiResponse<AcademicTermResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveAcademicTerm(
        Guid schoolUuid,
        [FromBody] SaveAcademicTermRequest request,
        [FromServices] IValidator<SaveAcademicTermRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await periodsService.SaveAcademicTermAsync(
            RequireAuthenticatedUser(), schoolUuid, null, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpPut("academic-terms/{academicTermUuid:guid}")]
    [ProducesResponseType<ApiResponse<AcademicTermResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveAcademicTerm(
        Guid schoolUuid,
        Guid academicTermUuid,
        [FromBody] SaveAcademicTermRequest request,
        [FromServices] IValidator<SaveAcademicTermRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await periodsService.SaveAcademicTermAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpDelete("academic-terms/{academicTermUuid:guid}")]
    public async Task<IActionResult> ArchiveAcademicTerm(
        Guid schoolUuid,
        Guid academicTermUuid,
        CancellationToken cancellationToken = default)
    {
        await periodsService.ArchiveAcademicTermAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken);
        return EmptyOkResponse("Academic term archived.");
    }

    [HttpPost("school-years/{schoolYearUuid:guid}/deped-calendar")]
    [ProducesResponseType<ApiResponse<DepedCalendarSetupResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ApplyDepedCalendarSetup(
        Guid schoolUuid,
        Guid schoolYearUuid,
        [FromBody] ApplyDepedCalendarSetupRequest request,
        [FromServices] IValidator<ApplyDepedCalendarSetupRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await periodsService.ApplyDepedCalendarSetupAsync(
            RequireAuthenticatedUser(), schoolUuid, schoolYearUuid, request, cancellationToken);
        return OkResponse(result);
    }
}
