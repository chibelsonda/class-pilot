namespace ClassPilot.Api.Features.Subscriptions.Entities;

public sealed class SubscriptionEntitlement
{
    public long SubscriptionId { get; set; }
    public string EntitlementKey { get; set; } = string.Empty;
    public bool? Enabled { get; set; }
    public int? LimitValue { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Subscription Subscription { get; set; } = null!;
}
