namespace ClassPilot.Api.Features.Notifications.Responses;

public sealed record NotificationResponse(
    Guid NotificationUuid,
    string EventType,
    string Title,
    string Body,
    Guid ScheduleVersionUuid,
    DateTimeOffset? ReadAt,
    DateTimeOffset CreatedAt);

public sealed record NotificationCenterResponse(
    int UnreadCount,
    IReadOnlyList<NotificationResponse> Notifications);

public sealed record NotificationPreferencesResponse(
    bool ScheduleSubmitted,
    bool ScheduleApproved,
    bool ScheduleChangesRequested,
    bool SchedulePublished,
    bool EmailEnabled);

public sealed record UnreadNotificationCountResponse(int UnreadCount);
