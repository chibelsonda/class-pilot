namespace ClassPilot.Api.Features.SchedulingPolicies.Entities;

public sealed class SchedulingPolicyProfile
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OptimizationPreset { get; set; } = "balanced";
    public short MaxConsecutivePeriods { get; set; } = 4;
    public short MinimizeTeacherGapsWeight { get; set; } = 70;
    public short MinimizeSectionGapsWeight { get; set; } = 70;
    public short DistributeSubjectsWeight { get; set; } = 80;
    public short MinimizeRoomTransfersWeight { get; set; } = 40;
    public short PreferredPeriodsWeight { get; set; } = 60;
    public short ReduceConsecutiveWeight { get; set; } = 60;
    public short DesignatedRoomsWeight { get; set; } = 50;
    public short BalanceEarlyLateWeight { get; set; } = 35;
    public short PreserveExistingWeight { get; set; } = 90;
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
