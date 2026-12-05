namespace ClassPilot.Api.Features.Notifications.Entities;

public sealed class Notification
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long RecipientUserId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public long ScheduleVersionId { get; set; }
    public long? SourceReviewId { get; set; }
    public long? SourceExceptionId { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
