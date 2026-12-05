namespace ClassPilot.Api.Features.Members.Requests;

public sealed record UpdateSchoolMemberRequest(string[] RoleCodes, string Status);

public sealed record InviteSchoolMemberRequest(string Email, string RoleCode, int ExpiresInDays = 7);

public sealed record ClaimSchoolInvitationRequest(string ClaimCode);
