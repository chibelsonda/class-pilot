namespace ClassPilot.Api.Features.Schools.Entities;

public sealed class Role
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsPlatformRole { get; set; }

    public ICollection<MembershipRole> MembershipRoles { get; set; } = [];
}
