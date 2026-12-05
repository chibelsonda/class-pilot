using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Rooms.Requests;
using ClassPilot.Api.Features.Rooms.Responses;
using ClassPilot.Api.Features.Rooms.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ValidationRange = System.ComponentModel.DataAnnotations.RangeAttribute;

namespace ClassPilot.Api.Features.Rooms.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}/rooms")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class RoomsController(RoomsService roomsService) : BaseApiController
{
    [HttpPost]
    [ProducesResponseType<ApiResponse<RoomResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Create(
        Guid schoolUuid,
        [FromBody] SaveRoomRequest request,
        [FromServices] IValidator<SaveRoomRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, null, request, validator, cancellationToken);

    [HttpPut("{roomUuid:guid}")]
    [ProducesResponseType<ApiResponse<RoomResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Update(
        Guid schoolUuid,
        Guid roomUuid,
        [FromBody] SaveRoomRequest request,
        [FromServices] IValidator<SaveRoomRequest> validator,
        CancellationToken cancellationToken = default) =>
        Save(schoolUuid, roomUuid, request, validator, cancellationToken);

    [HttpDelete("{roomUuid:guid}")]
    public async Task<IActionResult> Archive(Guid schoolUuid, Guid roomUuid, CancellationToken cancellationToken = default)
    {
        await roomsService.ArchiveAsync(RequireAuthenticatedUser(), schoolUuid, roomUuid, cancellationToken);
        return EmptyOkResponse("Room archived.");
    }

    [HttpGet]
    [ProducesResponseType<ApiResponse<PagedResponse<RoomResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> List(
        Guid schoolUuid,
        [FromQuery] string? search,
        [FromQuery, ValidationRange(1, int.MaxValue)] int page = 1,
        [FromQuery(Name = "page_size"), ValidationRange(1, 100)] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var result = await roomsService.ListAsync(
            RequireAuthenticatedUser(), schoolUuid, search, page, pageSize, cancellationToken);
        return OkResponse(result);
    }

    private async Task<IActionResult> Save(
        Guid schoolUuid,
        Guid? roomUuid,
        SaveRoomRequest request,
        IValidator<SaveRoomRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await roomsService.SaveAsync(
            RequireAuthenticatedUser(), schoolUuid, roomUuid, request, cancellationToken);
        return OkResponse(result);
    }
}
