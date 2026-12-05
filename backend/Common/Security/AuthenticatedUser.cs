using System.Security.Claims;
using System.Text.Json;

namespace ClassPilot.Api.Common.Security;

public sealed record AuthenticatedUser(Guid UserId, string ClaimsJson, string Role)
{
    public static AuthenticatedUser? FromPrincipal(ClaimsPrincipal principal)
    {
        var subject = principal.FindFirst("sub")?.Value
            ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var role = principal.FindFirst("role")?.Value;

        if (!Guid.TryParse(subject, out var userId)
            || !string.Equals(role, "authenticated", StringComparison.Ordinal))
        {
            return null;
        }

        return new AuthenticatedUser(userId, SerializeClaims(principal), "authenticated");
    }

    private static string SerializeClaims(ClaimsPrincipal principal)
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var claim in principal.Claims)
        {
            var name = NormalizeClaimName(claim.Type);
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!values.TryGetValue(name, out var existing))
            {
                values[name] = claim.Value;
                continue;
            }

            values[name] = existing switch
            {
                string existingValue => new[] { existingValue, claim.Value },
                string[] existingValues => existingValues
                    .Concat(new[] { claim.Value })
                    .ToArray(),
                _ => claim.Value
            };
        }

        return JsonSerializer.Serialize(values);
    }

    private static string NormalizeClaimName(string claimType) => claimType switch
    {
        ClaimTypes.NameIdentifier => "sub",
        ClaimTypes.Email => "email",
        ClaimTypes.Role => "role",
        _ when claimType.StartsWith("http://", StringComparison.Ordinal)
            || claimType.StartsWith("https://", StringComparison.Ordinal) => string.Empty,
        _ => claimType
    };
}
