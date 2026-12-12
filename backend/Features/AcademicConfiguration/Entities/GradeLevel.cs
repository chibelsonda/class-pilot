using ClassPilot.Api.Features.Schools.Entities;

namespace ClassPilot.Api.Features.AcademicConfiguration.Entities;

public sealed class GradeLevel
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public short GradeNumber { get; init; }
    public string Label { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public School School { get; set; } = null!;

    public static string StageFor(short gradeNumber) => gradeNumber <= 10 ? "junior_high" : "senior_high";
}
