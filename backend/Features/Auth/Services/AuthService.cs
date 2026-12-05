using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Auth.Requests;
using ClassPilot.Api.Features.Auth.Responses;
using ClassPilot.Api.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ClassPilot.Api.Features.Auth.Services;

public sealed class AuthService(AppDbContext dbContext, IOptions<JwtSettings> jwtOptions)
{
    private readonly JwtSettings jwtSettings = jwtOptions.Value;

    public async Task<AuthSessionResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        if (await dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            throw new InvalidOperationException("An account with this email already exists.");
        }

        var now = DateTime.UtcNow;
        var user = new User
        {
            Email = email,
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = PasswordHasher.Hash(request.Password),
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.Users.Add(user);

        var response = CreateSession(user, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        return response;
    }

    public async Task<AuthSessionResult?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Email == email,
            cancellationToken);
        if (user is null || !user.IsActive || !PasswordHasher.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var response = CreateSession(user, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        return response;
    }

    public async Task<AuthSessionResult?> RefreshAsync(
        string suppliedRefreshToken,
        CancellationToken cancellationToken)
    {
        var tokenHash = PasswordHasher.HashToken(suppliedRefreshToken.Trim());
        var now = DateTime.UtcNow;
        var session = await dbContext.AuthRefreshSessions
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.TokenHash == tokenHash, cancellationToken);
        if (session is null || session.ExpiresAt <= now || !session.User.IsActive)
        {
            return null;
        }

        var refreshToken = CreateOpaqueToken();
        session.ExpiresAt = now.AddDays(jwtSettings.RefreshTokenDays);
        session.LastUsedAt = now;
        session.TokenHash = PasswordHasher.HashToken(refreshToken);
        var response = CreateSessionResponse(session.User, session, now, refreshToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return response;
    }

    public async Task RevokeAsync(Guid userUuid, CancellationToken cancellationToken)
    {
        var sessions = await dbContext.AuthRefreshSessions
            .Where(session => session.User.Uuid == userUuid)
            .ToListAsync(cancellationToken);
        dbContext.AuthRefreshSessions.RemoveRange(sessions);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private AuthSessionResult CreateSession(
        User user,
        DateTime now)
    {
        var refreshToken = CreateOpaqueToken();
        var session = new AuthRefreshSession
        {
            User = user,
            TokenHash = PasswordHasher.HashToken(refreshToken),
            ExpiresAt = now.AddDays(jwtSettings.RefreshTokenDays),
            CreatedAt = now,
            LastUsedAt = now
        };
        dbContext.AuthRefreshSessions.Add(session);
        return CreateSessionResponse(user, session, now, refreshToken);
    }

    private AuthSessionResult CreateSessionResponse(
        User user,
        AuthRefreshSession session,
        DateTime now,
        string? refreshToken = null)
    {
        var expiresAt = now.AddMinutes(jwtSettings.AccessTokenMinutes);
        var accessToken = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: jwtSettings.Issuer,
            audience: jwtSettings.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Uuid.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("role", "authenticated"),
                new Claim("app_role", user.Role)
            ],
            expires: expiresAt,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SigningKey)),
                SecurityAlgorithms.HmacSha256)));

        return new AuthSessionResult(
            new AuthSessionResponse(
                accessToken,
                expiresAt,
                new AuthUserResponse(user.Uuid, user.Email, user.DisplayName, user.Role)),
            refreshToken ?? throw new InvalidOperationException("Refresh token is required."));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string CreateOpaqueToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}

public sealed record AuthSessionResult(AuthSessionResponse Session, string RefreshToken);
