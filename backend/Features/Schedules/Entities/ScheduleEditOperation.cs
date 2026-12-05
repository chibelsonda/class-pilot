namespace ClassPilot.Api.Features.Schedules.Entities;

public sealed class ScheduleEditOperation
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long ScheduleVersionId { get; set; }
    public Guid ActorUserId { get; set; }
    public string OperationType { get; set; } = string.Empty;
    public string BeforeState { get; set; } = "[]";
    public string AfterState { get; set; } = "[]";
    public bool IsApplied { get; set; } = true;
    public DateTime? UndoneAt { get; set; }
    public DateTime? RedoneAt { get; set; }
    public DateTime? SupersededAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
