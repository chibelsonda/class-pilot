namespace ClassPilot.Api.Features.Notifications.Entities;

public sealed class NotificationPreference
{
    public long SchoolId { get; set; }
    public long UserId { get; set; }
    public bool ScheduleSubmitted { get; set; } = true;
    public bool ScheduleApproved { get; set; } = true;
    public bool ScheduleChangesRequested { get; set; } = true;
    public bool SchedulePublished { get; set; } = true;
    public bool EmailEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
