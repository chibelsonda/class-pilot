using ClassPilot.Api.Features.Schools.Entities;

namespace ClassPilot.Api.Features.SchedulingInputs.Entities;

public sealed class ScheduleShift
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long AcademicTermId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public short StartsAtMinute { get; set; }
    public short EndsAtMinute { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public AcademicTerm AcademicTerm { get; set; } = null!;
    public ICollection<ScheduleTimeSlot> TimeSlots { get; set; } = [];
}
