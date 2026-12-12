using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.Schools.Entities;

namespace ClassPilot.Api.Features.Sections.Entities;

public sealed class Section
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public long SchoolYearId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public long GradeLevelId { get; set; }

    public int StudentCount { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public SchoolYear SchoolYear { get; set; } = null!;
    public GradeLevel GradeLevel { get; set; } = null!;
}
