namespace ClassPilot.Api.Features.SchedulingInputs.Entities;

public sealed class ScheduleTimeSlot
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long AcademicTermId { get; set; }
    public long ShiftId { get; set; }
    public short DayOfWeek { get; set; }
    public short Sequence { get; set; }
    public string Label { get; set; } = string.Empty;
    public short StartsAtMinute { get; set; }
    public short EndsAtMinute { get; set; }
    public string SlotType { get; set; } = "instructional";
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ScheduleShift Shift { get; set; } = null!;
}
