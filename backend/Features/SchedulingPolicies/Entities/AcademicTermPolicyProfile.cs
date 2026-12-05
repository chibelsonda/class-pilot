namespace ClassPilot.Api.Features.SchedulingPolicies.Entities;

public sealed class AcademicTermPolicyProfile
{
    public long SchoolId { get; set; }
    public long AcademicTermId { get; set; }
    public long PolicyProfileId { get; set; }
    public Guid? AssignedBy { get; set; }
    public DateTime AssignedAt { get; set; }
}
