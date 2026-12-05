namespace ClassPilot.Api.Features.Schools.Entities;

public sealed class MembershipRole
{
    public long MembershipId { get; set; }

    public long RoleId { get; set; }

    public SchoolMembership Membership { get; set; } = null!;

    public Role Role { get; set; } = null!;
}
