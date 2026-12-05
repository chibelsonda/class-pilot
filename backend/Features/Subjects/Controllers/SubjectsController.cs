using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Subjects.Requests;
using ClassPilot.Api.Features.Subjects.Responses;
using ClassPilot.Api.Features.Subjects.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ValidationRange = System.ComponentModel.DataAnnotations.RangeAttribute;

namespace ClassPilot.Api.Features.Subjects.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/subjects")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SubjectsController(SubjectsService subjectsService) : BaseApiController
{
    [HttpPost]
    [ProducesResponseType<ApiResponse<SubjectResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Create(
        Guid schoolUuid,
        [FromBody] SaveSubjectRequest request,
        [FromServices] IValidator<SaveSubjectRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, null, request, validator, cancellationToken);

    [HttpPut("{subjectUuid:guid}")]
    [ProducesResponseType<ApiResponse<SubjectResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Update(
        Guid schoolUuid,
        Guid subjectUuid,
        [FromBody] SaveSubjectRequest request,
        [FromServices] IValidator<SaveSubjectRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, subjectUuid, request, validator, cancellationToken);

    [HttpDelete("{subjectUuid:guid}")]
    public async Task<IActionResult> Archive(Guid schoolUuid, Guid subjectUuid, CancellationToken cancellationToken = default)
    {
        await subjectsService.ArchiveAsync(RequireAuthenticatedUser(), schoolUuid, subjectUuid, cancellationToken);
        return EmptyOkResponse("Subject archived.");
    }

    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<SubjectResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        Guid schoolUuid,
        [FromQuery] string? search,
        [FromQuery, ValidationRange(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "page_size"), ValidationRange(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await subjectsService.ListAsync(
            RequireAuthenticatedUser(), schoolUuid, search, page, pageSize, cancellationToken);
        return OkResponse(result);
    }

    private async Task<IActionResult> Save(
        Guid schoolUuid,
        Guid? subjectUuid,
        SaveSubjectRequest request,
        IValidator<SaveSubjectRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await subjectsService.SaveAsync(
            RequireAuthenticatedUser(), schoolUuid, subjectUuid, request, cancellationToken);
        return OkResponse(result);
    }
}
