using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Teachers.Requests;
using ClassPilot.Api.Features.Teachers.Responses;
using ClassPilot.Api.Features.Teachers.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ValidationRange = System.ComponentModel.DataAnnotations.RangeAttribute;

namespace ClassPilot.Api.Features.Teachers.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/teachers")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class TeachersController(TeachersService teachersService) : BaseApiController
{
    [HttpGet("{teacherUuid:guid}/specializations")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeacherSpecializationOptionResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListSpecializationOptions(
        Guid schoolUuid,
        Guid teacherUuid,
        CancellationToken cancellationToken = default)
    {
        var result = await teachersService.ListSpecializationOptionsAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPut("{teacherUuid:guid}/specializations")]
    [ProducesResponseType<ApiResponse<TeacherSpecializationsSavedResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveSpecializations(
        Guid schoolUuid,
        Guid teacherUuid,
        [FromBody] SaveTeacherSpecializationsRequest request,
        [FromServices] IValidator<SaveTeacherSpecializationsRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await teachersService.SaveSpecializationsAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost]
    [ProducesResponseType<ApiResponse<TeacherResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Create(
        Guid schoolUuid,
        [FromBody] SaveTeacherRequest request,
        [FromServices] IValidator<SaveTeacherRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await teachersService.CreateAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpPut("{teacherUuid:guid}")]
    [ProducesResponseType<ApiResponse<TeacherResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(
        Guid schoolUuid,
        Guid teacherUuid,
        [FromBody] SaveTeacherRequest request,
        [FromServices] IValidator<SaveTeacherRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await teachersService.UpdateAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, request, cancellationToken);
        return OkResponse(result);
    }

    [HttpDelete("{teacherUuid:guid}")]
    public async Task<IActionResult> Archive(
        Guid schoolUuid,
        Guid teacherUuid,
        CancellationToken cancellationToken = default)
    {
        await teachersService.ArchiveAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, cancellationToken);
        return EmptyOkResponse("Teacher archived.");
    }

    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<TeacherResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        Guid schoolUuid,
        [FromQuery] string? search,
        [FromQuery, ValidationRange(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "page_size"), ValidationRange(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await teachersService.ListAsync(
            RequireAuthenticatedUser(), schoolUuid, search, page, pageSize, cancellationToken);
        return OkResponse(result);
    }
}
