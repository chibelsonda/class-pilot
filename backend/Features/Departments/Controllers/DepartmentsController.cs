using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Departments.Requests;
using ClassPilot.Api.Features.Departments.Responses;
using ClassPilot.Api.Features.Departments.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ValidationRange = System.ComponentModel.DataAnnotations.RangeAttribute;

namespace ClassPilot.Api.Features.Departments.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/departments")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class DepartmentsController(DepartmentsService departmentsService) : BaseApiController
{
    [HttpPost]
    [ProducesResponseType<ApiResponse<DepartmentResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Create(
        Guid schoolUuid,
        [FromBody] SaveDepartmentRequest request,
        [FromServices] IValidator<SaveDepartmentRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, null, request, validator, cancellationToken);

    [HttpPut("{departmentUuid:guid}")]
    [ProducesResponseType<ApiResponse<DepartmentResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Update(
        Guid schoolUuid,
        Guid departmentUuid,
        [FromBody] SaveDepartmentRequest request,
        [FromServices] IValidator<SaveDepartmentRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, departmentUuid, request, validator, cancellationToken);

    [HttpDelete("{departmentUuid:guid}")]
    public async Task<IActionResult> Archive(Guid schoolUuid, Guid departmentUuid, CancellationToken cancellationToken = default)
    {
        await departmentsService.ArchiveAsync(RequireAuthenticatedUser(), schoolUuid, departmentUuid, cancellationToken);
        return EmptyOkResponse("Department archived.");
    }

    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<DepartmentResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        Guid schoolUuid,
        [FromQuery] string? search,
        [FromQuery, ValidationRange(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "page_size"), ValidationRange(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await departmentsService.ListAsync(
            RequireAuthenticatedUser(), schoolUuid, search, page, pageSize, cancellationToken);
        return OkResponse(result);
    }

    private async Task<IActionResult> Save(
        Guid schoolUuid,
        Guid? departmentUuid,
        SaveDepartmentRequest request,
        IValidator<SaveDepartmentRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await departmentsService.SaveAsync(
            RequireAuthenticatedUser(), schoolUuid, departmentUuid, request, cancellationToken);
        return OkResponse(result);
    }
}
