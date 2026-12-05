namespace ClassPilot.Api.Features.AcademicConfiguration.Entities;

public sealed class GradeLevel
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public short GradeNumber { get; set; }
    public string Label { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
