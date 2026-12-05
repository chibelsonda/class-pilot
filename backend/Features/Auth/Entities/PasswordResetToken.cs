namespace ClassPilot.Api.Features.Auth.Entities;

public sealed class PasswordResetToken
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? ConsumedAt { get; set; }

    public User User { get; set; } = null!;
}
