using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Teachers.Entities;

namespace ClassPilot.Api.Features.Substitutions.Entities;

public sealed class TeacherAbsence
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long AcademicTermId { get; set; }
    public long TeacherId { get; set; }
    public DateOnly AbsenceDate { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public Guid SubmittedBy { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public School School { get; set; } = null!;
    public AcademicTerm AcademicTerm { get; set; } = null!;
    public Teacher Teacher { get; set; } = null!;
}
