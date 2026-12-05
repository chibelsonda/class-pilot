using System.Net;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Notifications.Entities;
using ClassPilot.Api.Features.Notifications.Requests;
using ClassPilot.Api.Features.Notifications.Responses;
using ClassPilot.Api.Features.Schedules.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Notifications.Services;

public sealed class NotificationsService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task CreateScheduleReviewNotificationsAsync(
        ScheduleReview review,
        ScheduleVersion version,
        CancellationToken cancellationToken)
    {
        var recipientsQuery = dbContext.SchoolMemberships
            .Where(membership => membership.SchoolId == review.SchoolId
                && membership.Status == "active"
                && membership.User.Uuid != review.ReviewerUserId);
        if (review.Action == "submitted")
        {
            recipientsQuery = recipientsQuery.Where(membership =>
                membership.MembershipRoles.Any(role =>
                    role.Role.Code == "school_administrator"
                    || role.Role.Code == "principal"));
        }
        else
        {
            recipientsQuery = recipientsQuery.Where(membership =>
                membership.User.Uuid == version.CreatedBy);
        }

        var recipients = await recipientsQuery
            .Select(membership => new
            {
                membership.UserId
            })
            .Distinct()
            .ToListAsync(cancellationToken);
        if (recipients.Count == 0)
        {
            return;
        }

        var userIds = recipients.Select(recipient => recipient.UserId).ToArray();
        var preferences = await dbContext.NotificationPreferences
            .AsNoTracking()
            .Where(preference => preference.SchoolId == review.SchoolId
                && userIds.Contains(preference.UserId))
            .ToDictionaryAsync(preference => preference.UserId, cancellationToken);
        var (eventType, title, body, preferenceEnabled) = ReviewNotificationContent(review.Action, version.VersionNumber);

        foreach (var recipient in recipients)
        {
            if (preferences.TryGetValue(recipient.UserId, out var preference)
                && !preferenceEnabled(preference))
            {
                continue;
            }

            dbContext.Notifications.Add(new Notification
            {
                SchoolId = review.SchoolId,
                RecipientUserId = recipient.UserId,
                EventType = eventType,
                Title = title,
                Body = body,
                ScheduleVersionId = review.ScheduleVersionId,
                SourceReviewId = review.Id,
                CreatedAt = review.CreatedAt
            });
        }
    }

    public async Task<NotificationCenterResponse> GetCenterAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        int limit,
        bool unreadOnly,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var userId = await RequireUserIdAsync(user, cancellationToken);
        var notificationsQuery = dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.SchoolId == schoolId
                && notification.RecipientUserId == userId);

        var unreadCount = await notificationsQuery
            .CountAsync(notification => notification.ReadAt == null, cancellationToken);
        var notifications = await notificationsQuery
            .Where(notification => !unreadOnly || notification.ReadAt == null)
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.Id)
            .Take(limit)
            .Join(
                dbContext.ScheduleVersions,
                notification => new { notification.SchoolId, notification.ScheduleVersionId },
                version => new { version.SchoolId, ScheduleVersionId = version.Id },
                (notification, version) => new NotificationResponse(
                    notification.Uuid,
                    notification.EventType,
                    notification.Title,
                    notification.Body,
                    version.Uuid,
                    notification.ReadAt.HasValue
                        ? ToDateTimeOffset(notification.ReadAt.Value)
                        : null,
                    ToDateTimeOffset(notification.CreatedAt)))
            .ToListAsync(cancellationToken);

        return new NotificationCenterResponse(unreadCount, notifications);
    }

    public async Task<UnreadNotificationCountResponse> MarkReadAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        MarkNotificationsReadRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var userId = await RequireUserIdAsync(user, cancellationToken);
        var notifications = await dbContext.Notifications
            .Where(notification => notification.SchoolId == schoolId
                && notification.RecipientUserId == userId
                && notification.ReadAt == null
                && (!request.NotificationUuid.HasValue || notification.Uuid == request.NotificationUuid.Value))
            .ToListAsync(cancellationToken);

        if (request.NotificationUuid.HasValue && notifications.Count == 0)
        {
            var notificationExists = await dbContext.Notifications.AnyAsync(notification =>
                notification.SchoolId == schoolId
                && notification.RecipientUserId == userId
                && notification.Uuid == request.NotificationUuid.Value, cancellationToken);
            if (!notificationExists)
            {
                throw new AppException("Notification was not found.", HttpStatusCode.NotFound);
            }
        }

        var readAt = DateTime.UtcNow;
        foreach (var notification in notifications)
        {
            notification.ReadAt = readAt;
        }

        if (notifications.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var unreadCount = await dbContext.Notifications.CountAsync(notification =>
            notification.SchoolId == schoolId
            && notification.RecipientUserId == userId
            && notification.ReadAt == null, cancellationToken);
        return new UnreadNotificationCountResponse(unreadCount);
    }

    public async Task<NotificationPreferencesResponse> GetPreferencesAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var userId = await RequireUserIdAsync(user, cancellationToken);
        var preferences = await dbContext.NotificationPreferences
            .AsNoTracking()
            .SingleOrDefaultAsync(preference => preference.SchoolId == schoolId
                && preference.UserId == userId, cancellationToken);
        return ToResponse(preferences);
    }

    public async Task<NotificationPreferencesResponse> SavePreferencesAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        SaveNotificationPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var userId = await RequireUserIdAsync(user, cancellationToken);
        var preferences = await dbContext.NotificationPreferences
            .SingleOrDefaultAsync(preference => preference.SchoolId == schoolId
                && preference.UserId == userId, cancellationToken);
        if (preferences is null)
        {
            preferences = new NotificationPreference
            {
                SchoolId = schoolId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };
            dbContext.NotificationPreferences.Add(preferences);
        }

        preferences.ScheduleSubmitted = request.ScheduleSubmitted;
        preferences.ScheduleApproved = request.ScheduleApproved;
        preferences.ScheduleChangesRequested = request.ScheduleChangesRequested;
        preferences.SchedulePublished = request.SchedulePublished;
        preferences.EmailEnabled = request.EmailEnabled;
        preferences.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToResponse(preferences);
    }

    private static NotificationPreferencesResponse ToResponse(NotificationPreference? preferences) =>
        preferences is null
            ? new NotificationPreferencesResponse(true, true, true, true, false)
            : new NotificationPreferencesResponse(
                preferences.ScheduleSubmitted,
                preferences.ScheduleApproved,
                preferences.ScheduleChangesRequested,
                preferences.SchedulePublished,
                preferences.EmailEnabled);

    private async Task<long> RequireUserIdAsync(
        AuthenticatedUser user,
        CancellationToken cancellationToken) =>
        await dbContext.Users
            .Where(candidate => candidate.Uuid == user.UserId && candidate.IsActive)
            .Select(candidate => (long?)candidate.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("The authenticated user was not found.", HttpStatusCode.Unauthorized);

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static (string EventType, string Title, string Body, Func<NotificationPreference, bool> PreferenceEnabled)
        ReviewNotificationContent(string action, int versionNumber) => action switch
        {
            "submitted" => (
                "schedule_submitted",
                "Schedule ready for review",
                $"Schedule version {versionNumber} is waiting for approval.",
                preference => preference.ScheduleSubmitted),
            "approved" => (
                "schedule_approved",
                "Schedule approved",
                $"Schedule version {versionNumber} was approved and is ready to publish.",
                preference => preference.ScheduleApproved),
            "changes_requested" => (
                "schedule_changes_requested",
                "Schedule changes requested",
                $"Schedule version {versionNumber} needs updates before it can be approved.",
                preference => preference.ScheduleChangesRequested),
            "published" => (
                "schedule_published",
                "Schedule published",
                $"Schedule version {versionNumber} is now the published master timetable.",
                preference => preference.SchedulePublished),
            _ => throw new InvalidOperationException($"Unsupported schedule review action: {action}")
        };
}
