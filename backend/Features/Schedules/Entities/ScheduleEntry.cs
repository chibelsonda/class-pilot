using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Entities;

namespace ClassPilot.Api.Features.Schedules.Entities;

public sealed class ScheduleEntry
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long ScheduleVersionId { get; set; }
    public long TeachingAssignmentId { get; set; }
    public long RoomId { get; set; }
    public long? ScheduleTimeSlotId { get; set; }
    public short MeetingIndex { get; set; }
    public short DayOfWeek { get; set; }
    public short StartsAtMinute { get; set; }
    public short EndsAtMinute { get; set; }
    public bool IsLocked { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ScheduleVersion ScheduleVersion { get; set; } = null!;
    public TeachingAssignment TeachingAssignment { get; set; } = null!;
    public Room Room { get; set; } = null!;
    public ScheduleTimeSlot? ScheduleTimeSlot { get; set; }
}
