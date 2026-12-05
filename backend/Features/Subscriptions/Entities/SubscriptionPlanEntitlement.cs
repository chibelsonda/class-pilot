namespace ClassPilot.Api.Features.Subscriptions.Entities;

public sealed class SubscriptionPlanEntitlement
{
    public long PlanId { get; set; }
    public string EntitlementKey { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public int? LimitValue { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;
}
