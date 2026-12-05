namespace ClassPilot.Api.Features.SchedulingInputs.Entities;

public sealed class WorkloadPolicyVersion
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int OrdinaryDailyMinutes { get; set; }
    public int OrdinaryWeeklyMinutes { get; set; }
    public int OverloadDailyCeilingMinutes { get; set; }
    public int OverloadWeeklyCeilingMinutes { get; set; }
    public int WorkdayMinutes { get; set; }
    public int ClassAdvisingDailyMinutes { get; set; }
    public string SourceReference { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
    public string ImplementationSourceUrl { get; set; } = string.Empty;
    public DateOnly ReviewedOn { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateTime CreatedAt { get; set; }
}
