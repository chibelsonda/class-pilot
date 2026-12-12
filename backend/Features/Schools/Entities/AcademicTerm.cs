namespace ClassPilot.Api.Features.Schools.Entities;

public sealed class AcademicTerm
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public long SchoolYearId { get; set; }

    public string Name { get; set; } = string.Empty;

    public short Sequence { get; set; }

    public DateOnly StartsOn { get; set; }

    public DateOnly EndsOn { get; set; }

    public bool IsActive { get; set; }

    public long SchedulingInputRevision { get; set; }

    public DateTime? ArchivedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public SchoolYear SchoolYear { get; set; } = null!;

    public School School { get; set; } = null!;
}
