using ClassPilot.Api.Features.Auth.Entities;

namespace ClassPilot.Api.Features.Schools.Entities;

public sealed class SchoolMembership
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public long UserId { get; set; }

    public string Status { get; set; } = "invited";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public School School { get; set; } = null!;

    public User User { get; set; } = null!;

    public ICollection<MembershipRole> MembershipRoles { get; set; } = [];
}
