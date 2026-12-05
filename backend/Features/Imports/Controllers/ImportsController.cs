using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Imports.Requests;
using ClassPilot.Api.Features.Imports.Responses;
using ClassPilot.Api.Features.Imports.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Imports.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/imports")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class ImportsController(ImportsService importsService) : BaseApiController
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ImportJobResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListJobs(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await importsService.ListJobsAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpGet("{jobUuid:guid}/errors")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ImportErrorResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetErrors(
        Guid schoolUuid,
        Guid jobUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await importsService.GetErrorsAsync(
            RequireAuthenticatedUser(), schoolUuid, jobUuid, cancellationToken));

    [HttpPost]
    [ProducesResponseType<ApiResponse<ImportResultResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Import(
        Guid schoolUuid,
        [FromBody] ImportSchoolDataRequest request,
        [FromServices] IValidator<ImportSchoolDataRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await importsService.ImportAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }
}
