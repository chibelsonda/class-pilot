namespace ClassPilot.Api.Features.Subscriptions.Entities;

using ClassPilot.Api.Features.Schools.Entities;

public sealed class BillingRequest
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long RequestedPlanId { get; set; }
    public string RequestedInterval { get; set; } = "monthly";
    public string Status { get; set; } = "pending";
    public string? Notes { get; set; }
    public long RequestedByUserId { get; set; }
    public long? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }
    public string? ExternalReference { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public SubscriptionPlan RequestedPlan { get; set; } = null!;
    public School School { get; set; } = null!;
}
