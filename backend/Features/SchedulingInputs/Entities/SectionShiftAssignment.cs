namespace ClassPilot.Api.Features.SchedulingInputs.Entities;

public sealed class SectionShiftAssignment
{
    public long SchoolId { get; set; }
    public long SchoolYearId { get; set; }
    public long AcademicTermId { get; set; }
    public long SectionId { get; set; }
    public long ShiftId { get; set; }
    public DateTime CreatedAt { get; set; }
    public ScheduleShift Shift { get; set; } = null!;
}
