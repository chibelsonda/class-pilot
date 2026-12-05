using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.Members.Requests;
using ClassPilot.Api.Features.Members.Responses;
using ClassPilot.Api.Features.Members.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.Members.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class MembersController(MembersService membersService) : BaseApiController
{
    [HttpPost("/api/v1/invitations/claim")]
    public async Task<IActionResult> ClaimInvitation(
        [FromBody] ClaimSchoolInvitationRequest request,
        [FromServices] IValidator<ClaimSchoolInvitationRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await membersService.ClaimInvitationAsync(
            RequireAuthenticatedUser(), request, cancellationToken));
    }

    [HttpGet("members")]
    public async Task<IActionResult> ListMembers(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await membersService.ListMembersAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPut("members/{membershipUuid:guid}")]
    public async Task<IActionResult> UpdateMember(
        Guid schoolUuid, Guid membershipUuid,
        [FromBody] UpdateSchoolMemberRequest request,
        [FromServices] IValidator<UpdateSchoolMemberRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await membersService.UpdateMemberAsync(
            RequireAuthenticatedUser(), schoolUuid, membershipUuid, request, cancellationToken));
    }

    [HttpGet("invitations")]
    public async Task<IActionResult> ListInvitations(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await membersService.ListInvitationsAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPost("invitations")]
    public async Task<IActionResult> InviteMember(
        Guid schoolUuid,
        [FromBody] InviteSchoolMemberRequest request,
        [FromServices] IValidator<InviteSchoolMemberRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return CreatedResponse(await membersService.InviteMemberAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("invitations/{invitationUuid:guid}")]
    public async Task<IActionResult> RevokeInvitation(
        Guid schoolUuid, Guid invitationUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await membersService.RevokeInvitationAsync(
            RequireAuthenticatedUser(), schoolUuid, invitationUuid, cancellationToken));
}
