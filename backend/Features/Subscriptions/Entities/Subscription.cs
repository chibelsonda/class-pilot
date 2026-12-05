namespace ClassPilot.Api.Features.Subscriptions.Entities;

public sealed class Subscription
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long PlanId { get; set; }
    public string Status { get; set; } = "trialing";
    public string BillingInterval { get; set; } = "monthly";
    public DateTime StartsAt { get; set; }
    public DateTime? TrialEndsAt { get; set; }
    public DateTime? CurrentPeriodEndsAt { get; set; }
    public DateTime? GraceEndsAt { get; set; }
    public string ProviderCode { get; set; } = "manual";
    public string? ExternalReference { get; set; }
    public long? CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? CanceledAt { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;
    public ICollection<SubscriptionEntitlement> Entitlements { get; set; } = [];
}
