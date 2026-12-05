namespace ClassPilot.Api.Features.Schools.Entities;

public sealed class SchoolYear
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateOnly StartsOn { get; set; }

    public DateOnly EndsOn { get; set; }

    public bool IsActive { get; set; }

    public DateTime? ArchivedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public School School { get; set; } = null!;

    public ICollection<AcademicTerm> AcademicTerms { get; set; } = [];
}
