using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Schools.Entities;

namespace ClassPilot.Api.Features.Members.Entities;

public sealed class SchoolInvitation
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public string Email { get; set; } = string.Empty;

    public long RoleId { get; set; }

    public byte[] TokenHash { get; set; } = [];

    public string Status { get; set; } = "pending";

    public DateTime ExpiresAt { get; set; }

    public long InvitedByUserId { get; set; }

    public long? AcceptedByUserId { get; set; }

    public DateTime? AcceptedAt { get; set; }

    public string DeliveryStatus { get; set; } = "pending";

    public int DeliveryAttempts { get; set; }

    public DateTime? LastDeliveryAt { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public string? LastDeliveryError { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public School School { get; set; } = null!;

    public Role Role { get; set; } = null!;

    public User InvitedByUser { get; set; } = null!;

    public User? AcceptedByUser { get; set; }
}
