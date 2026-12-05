namespace ClassPilot.Api.Features.Notifications.Requests;

public sealed record MarkNotificationsReadRequest(Guid? NotificationUuid);

public sealed record SaveNotificationPreferencesRequest(
    bool ScheduleSubmitted,
    bool ScheduleApproved,
    bool ScheduleChangesRequested,
    bool SchedulePublished,
    bool EmailEnabled);
