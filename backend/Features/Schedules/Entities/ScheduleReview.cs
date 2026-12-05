namespace ClassPilot.Api.Features.Schedules.Entities;

public sealed class ScheduleReview
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long ScheduleVersionId { get; set; }
    public Guid ReviewerUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public ScheduleVersion ScheduleVersion { get; set; } = null!;
}
