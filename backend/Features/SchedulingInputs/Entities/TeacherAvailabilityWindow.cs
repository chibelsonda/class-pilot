using ClassPilot.Api.Features.Teachers.Entities;

namespace ClassPilot.Api.Features.SchedulingInputs.Entities;

public sealed class TeacherAvailabilityWindow
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long AcademicTermId { get; set; }
    public long TeacherId { get; set; }
    public short DayOfWeek { get; set; }
    public short StartsAtMinute { get; set; }
    public short EndsAtMinute { get; set; }
    public string AvailabilityType { get; set; } = "available";
    public string? Note { get; set; }
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Teacher Teacher { get; set; } = null!;
}
