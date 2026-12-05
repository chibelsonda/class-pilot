namespace ClassPilot.Api.Features.Schedules.Entities;

public sealed class ScheduleChangeEvent
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long ScheduleVersionId { get; set; }
    public Guid ScheduleVersionUuid { get; set; }
    public int Revision { get; set; }
    public string Status { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
