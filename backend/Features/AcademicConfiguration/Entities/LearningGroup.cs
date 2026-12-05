using ClassPilot.Api.Features.Schools.Entities;

namespace ClassPilot.Api.Features.AcademicConfiguration.Entities;

public sealed class LearningGroup
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long SchoolYearId { get; set; }
    public long? AcademicTermId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string GroupType { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public SchoolYear SchoolYear { get; set; } = null!;
    public AcademicTerm? AcademicTerm { get; set; }
}
