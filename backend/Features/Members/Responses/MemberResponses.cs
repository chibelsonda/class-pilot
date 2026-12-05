namespace ClassPilot.Api.Features.Members.Responses;

public sealed record SchoolMemberResponse(
    Guid MembershipUuid,
    string DisplayName,
    string Email,
    string Status,
    IReadOnlyList<string> RoleCodes,
    bool IsCurrentUser,
    DateTimeOffset JoinedAt,
    DateTimeOffset UpdatedAt);

public sealed record InvitationResponse(
    Guid InvitationUuid,
    string Email,
    string RoleCode,
    string Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt,
    string DeliveryStatus,
    int DeliveryAttempts,
    DateTimeOffset? LastDeliveryAt,
    DateTimeOffset? DeliveredAt,
    string? LastDeliveryError);

public sealed record CreatedInvitationResponse(
    Guid InvitationUuid,
    string Email,
    string RoleCode,
    DateTimeOffset ExpiresAt,
    string ClaimCode,
    string DeliveryStatus,
    string? DeliveryErrorCode);

public sealed record InvitationMutationResponse(Guid InvitationUuid, string Status);
