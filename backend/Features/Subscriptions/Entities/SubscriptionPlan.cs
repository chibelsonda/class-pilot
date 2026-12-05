namespace ClassPilot.Api.Features.Subscriptions.Entities;

public sealed class SubscriptionPlan
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Currency { get; set; } = "PHP";
    public long? MonthlyPriceMinor { get; set; }
    public long? AnnualPriceMinor { get; set; }
    public short TrialDays { get; set; }
    public bool IsDefaultTrial { get; set; }
    public bool IsActive { get; set; } = true;
    public short SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ICollection<SubscriptionPlanEntitlement> Entitlements { get; set; } = [];
}
