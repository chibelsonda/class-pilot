using ClassPilot.Api.Features.AcademicConfiguration.Entities;

namespace ClassPilot.Api.Features.Schools.Entities;

public sealed class School
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = string.Empty;

    public string? SchoolCode { get; set; }

    public string SchoolType { get; set; } = "public_secondary";

    public string? Region { get; set; }

    public string? SchoolsDivision { get; set; }

    public string? District { get; set; }

    public string? Address { get; set; }

    public string? SchoolHeadName { get; set; }

    public string? ContactEmail { get; set; }

    public string? ContactPhone { get; set; }

    public string? LogoPath { get; set; }

    public Guid? LogoAssetUuid { get; set; }

    public string Timezone { get; set; } = "Asia/Manila";

    public string Status { get; set; } = "active";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<SchoolMembership> Memberships { get; set; } = [];

    public ICollection<SchoolYear> SchoolYears { get; set; } = [];

    public ICollection<GradeLevel> GradeLevels { get; set; } = [];
}
