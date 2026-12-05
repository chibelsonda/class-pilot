namespace ClassPilot.Api.Features.Platform.Entities;

using ClassPilot.Api.Features.Auth.Entities;

public sealed class PlatformAdministrator
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public string Status { get; set; } = "active";
    public long? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public User User { get; set; } = null!;
}
