using System.Security.Claims;

namespace ClassPilot.Api.Common.Security;

public static class RequestUserExtensions
{
    public static AuthenticatedUser RequireAuthenticatedUser(this ClaimsPrincipal principal)
        => AuthenticatedUser.FromPrincipal(principal)
            ?? throw new UnauthorizedAccessException("Authentication is required.");
}
