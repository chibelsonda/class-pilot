namespace ClassPilot.Api.Features.Auth.Responses;

public sealed record AuthUserResponse(Guid Uuid, string Email, string DisplayName, string Role);

public sealed record AuthSessionResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    AuthUserResponse User);
