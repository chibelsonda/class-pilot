using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using System.Text.Json;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Auth.Requests;
using ClassPilot.Api.Features.Auth.Responses;
using ClassPilot.Api.Features.Platform.Entities;
using ClassPilot.Api.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ClassPilot.Api.Features.Auth.Services;

public sealed class AuthService(
    AppDbContext dbContext,
    IOptions<JwtSettings> jwtOptions,
    IOptions<PasswordResetOptions> passwordResetOptions,
    IPasswordResetEmailSender passwordResetEmailSender,
    ILogger<AuthService> logger)
{
    private readonly JwtSettings jwtSettings = jwtOptions.Value;
    private readonly PasswordResetOptions resetOptions = passwordResetOptions.Value;

    public async Task RequestPasswordResetAsync(
        string? requestedEmail,
        CancellationToken cancellationToken)
    {
        var startedAt = Stopwatch.GetTimestamp();
        var email = NormalizeEmail(requestedEmail);
        var user = IsEmailShapeValid(email)
            ? await dbContext.Users.SingleOrDefaultAsync(
                candidate => candidate.Email == email && candidate.IsActive,
                cancellationToken)
            : null;

        if (user is not null)
        {
            var now = DateTime.UtcNow;
            var rawToken = CreateOpaqueToken();
            var expiresAt = now.AddMinutes(resetOptions.TokenLifetimeMinutes);
            var existingTokens = await dbContext.PasswordResetTokens
                .Where(token => token.UserId == user.Id && token.ConsumedAt == null)
                .ToListAsync(cancellationToken);
            dbContext.PasswordResetTokens.RemoveRange(existingTokens);
            dbContext.PasswordResetTokens.Add(new PasswordResetToken
            {
                User = user,
                TokenHash = PasswordHasher.HashToken(rawToken),
                CreatedAt = now,
                ExpiresAt = expiresAt
            });
            AddAudit(user.Uuid, "auth.password_reset_requested");
            await dbContext.SaveChangesAsync(cancellationToken);

            var resetUrl = BuildResetUrl(rawToken);
            try
            {
                await passwordResetEmailSender.SendAsync(
                    new PasswordResetEmail(user.Email, resetUrl, expiresAt),
                    cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError("Password reset email delivery timed out. ExceptionType: {ExceptionType}",
                    nameof(OperationCanceledException));
            }
            catch (Exception exception)
            {
                logger.LogError("Password reset email delivery failed. ExceptionType: {ExceptionType}",
                    exception.GetType().Name);
            }
        }

        // Equalize the cheap unknown/malformed path with a password-hash-sized unit of work.
        _ = PasswordHasher.Hash("password-reset-timing-padding");
        await DelayToMinimumAsync(startedAt, cancellationToken);
    }

    public async Task ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var rawToken = request.Token?.Trim();
        if (string.IsNullOrWhiteSpace(rawToken)) throw InvalidResetToken();

        var tokenHash = PasswordHasher.HashToken(rawToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var candidate = await dbContext.PasswordResetTokens
            .Include(token => token.User)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        var now = DateTime.UtcNow;
        if (candidate is null
            || candidate.ConsumedAt is not null
            || candidate.ExpiresAt <= now
            || !candidate.User.IsActive
            || !PasswordHasher.TokenHashesMatch(candidate.TokenHash, tokenHash))
        {
            throw InvalidResetToken();
        }

        var consumed = await dbContext.PasswordResetTokens
            .Where(token => token.Id == candidate.Id && token.ConsumedAt == null && token.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.ConsumedAt, now), cancellationToken);
        if (consumed != 1) throw InvalidResetToken();

        candidate.User.PasswordHash = PasswordHasher.Hash(request.Password);
        candidate.User.UpdatedAt = now;
        var sessions = await dbContext.AuthRefreshSessions
            .Where(session => session.UserId == candidate.UserId)
            .ToListAsync(cancellationToken);
        dbContext.AuthRefreshSessions.RemoveRange(sessions);
        AddAudit(candidate.User.Uuid, "auth.password_reset_completed");
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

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

    public static string NormalizeEmail(string? email) => email?.Trim().ToLowerInvariant() ?? string.Empty;

    private static bool IsEmailShapeValid(string email)
        => email.Length is >= 3 and <= 320
            && email.Contains('@', StringComparison.Ordinal)
            && email.IndexOf('@') > 0
            && email.IndexOf('@') < email.Length - 1;

    private string BuildResetUrl(string rawToken)
        => $"{resetOptions.PublicOrigin.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(rawToken)}";

    private async Task DelayToMinimumAsync(long startedAt, CancellationToken cancellationToken)
    {
        var elapsedMilliseconds = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
        var remaining = resetOptions.MinimumResponseMilliseconds - elapsedMilliseconds;
        if (remaining > 0) await Task.Delay(TimeSpan.FromMilliseconds(remaining), cancellationToken);
    }

    private void AddAudit(Guid userUuid, string action) => dbContext.PlatformAuditLogs.Add(new PlatformAuditLog
    {
        Action = action,
        ResourceType = "user",
        ResourceUuid = userUuid,
        ChangeSummary = JsonSerializer.Serialize(new { }),
        CreatedAt = DateTime.UtcNow
    });

    private static AppException InvalidResetToken() =>
        new("The password reset link is invalid or expired.", System.Net.HttpStatusCode.BadRequest);

    private static string CreateOpaqueToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
}

public sealed record AuthSessionResult(AuthSessionResponse Session, string RefreshToken);
