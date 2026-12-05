using NpgsqlTypes;

namespace ClassPilot.Api.Features.Schedules.Entities;

public sealed class ScheduleResourceBooking
{
    public long ScheduleVersionId { get; set; }
    public long SchoolId { get; set; }
    public long ScheduleEntryId { get; set; }
    public string ResourceKind { get; set; } = string.Empty;
    public long ResourceId { get; set; }
    public short DayOfWeek { get; set; }
    public NpgsqlRange<int> MinuteRange { get; set; }
    public ScheduleVersion ScheduleVersion { get; set; } = null!;
    public ScheduleEntry ScheduleEntry { get; set; } = null!;
}
