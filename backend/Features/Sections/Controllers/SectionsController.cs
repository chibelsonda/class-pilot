using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Sections.Requests;
using ClassPilot.Api.Features.Sections.Responses;
using ClassPilot.Api.Features.Sections.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ValidationRange = System.ComponentModel.DataAnnotations.RangeAttribute;

namespace ClassPilot.Api.Features.Sections.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/sections")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SectionsController(SectionsService sectionsService) : BaseApiController
{
    [HttpPost]
    [ProducesResponseType<ApiResponse<SectionResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Create(
        Guid schoolUuid,
        [FromBody] SaveSectionRequest request,
        [FromServices] IValidator<SaveSectionRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, null, request, validator, cancellationToken);

    [HttpPut("{sectionUuid:guid}")]
    [ProducesResponseType<ApiResponse<SectionResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Update(
        Guid schoolUuid,
        Guid sectionUuid,
        [FromBody] SaveSectionRequest request,
        [FromServices] IValidator<SaveSectionRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, sectionUuid, request, validator, cancellationToken);

    [HttpDelete("{sectionUuid:guid}")]
    public async Task<IActionResult> Archive(Guid schoolUuid, Guid sectionUuid, CancellationToken cancellationToken = default)
    {
        await sectionsService.ArchiveAsync(RequireAuthenticatedUser(), schoolUuid, sectionUuid, cancellationToken);
        return EmptyOkResponse("Section archived.");
    }

    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<SectionResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        Guid schoolUuid,
        [FromQuery(Name = "school_year_uuid")] Guid schoolYearUuid,
        [FromQuery] string? search,
        [FromQuery, ValidationRange(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "page_size"), ValidationRange(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await sectionsService.ListAsync(
            RequireAuthenticatedUser(), schoolUuid, schoolYearUuid, search, page, pageSize, cancellationToken);
        return OkResponse(result);
    }

    private async Task<IActionResult> Save(
        Guid schoolUuid,
        Guid? sectionUuid,
        SaveSectionRequest request,
        IValidator<SaveSectionRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await sectionsService.SaveAsync(
            RequireAuthenticatedUser(), schoolUuid, sectionUuid, request, cancellationToken);
        return OkResponse(result);
    }
}
