using ClassPilot.Api.Features.Notifications.Entities;
using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Substitutions.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Notifications.Persistence;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications", "app", table =>
        {
            table.HasCheckConstraint(
                "ck_notifications_event_type",
                "event_type IN ('schedule_submitted', 'schedule_approved', 'schedule_changes_requested', 'schedule_published', 'substitution_assigned', 'substitution_cancelled')");
            table.HasCheckConstraint(
                "ck_notifications_title_length",
                "length(title) BETWEEN 1 AND 160");
            table.HasCheckConstraint(
                "ck_notifications_body_length",
                "length(body) BETWEEN 1 AND 500");
            table.HasCheckConstraint(
                "ck_notifications_one_source",
                "num_nonnulls(source_review_id, source_exception_id) = 1");
        });

        builder.HasKey(notification => notification.Id);
        builder.Property(notification => notification.Id)
            .HasColumnName("id")
            .UseIdentityAlwaysColumn();
        builder.Property(notification => notification.Uuid)
            .HasColumnName("uuid")
            .HasDefaultValueSql("gen_random_uuid()");
        builder.Property(notification => notification.SchoolId).HasColumnName("school_id");
        builder.Property(notification => notification.RecipientUserId).HasColumnName("recipient_user_id");
        builder.Property(notification => notification.EventType)
            .HasColumnName("event_type")
            .HasMaxLength(40)
            .IsRequired();
        builder.Property(notification => notification.Title)
            .HasColumnName("title")
            .HasMaxLength(160)
            .IsRequired();
        builder.Property(notification => notification.Body)
            .HasColumnName("body")
            .HasMaxLength(500)
            .IsRequired();
        builder.Property(notification => notification.ScheduleVersionId).HasColumnName("schedule_version_id");
        builder.Property(notification => notification.SourceReviewId).HasColumnName("source_review_id");
        builder.Property(notification => notification.SourceExceptionId).HasColumnName("source_exception_id");
        builder.Property(notification => notification.ReadAt).HasColumnName("read_at");
        builder.Property(notification => notification.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");

        builder.HasIndex(notification => notification.Uuid).IsUnique();
        builder.HasIndex(notification => new
        {
            notification.SchoolId,
            notification.RecipientUserId,
            notification.CreatedAt
        });
        builder.HasIndex(notification => new
        {
            notification.SchoolId,
            notification.RecipientUserId,
            notification.CreatedAt
        }).HasFilter("read_at IS NULL");
        builder.HasIndex(notification => new { notification.SourceReviewId, notification.RecipientUserId })
            .IsUnique()
            .HasFilter("source_review_id IS NOT NULL");
        builder.HasIndex(notification => new { notification.SourceExceptionId, notification.RecipientUserId })
            .IsUnique()
            .HasFilter("source_exception_id IS NOT NULL");

        builder.HasOne<ScheduleVersion>()
            .WithMany()
            .HasForeignKey(notification => new { notification.SchoolId, notification.ScheduleVersionId })
            .HasPrincipalKey(version => new { version.SchoolId, version.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<School>()
            .WithMany()
            .HasForeignKey(notification => notification.SchoolId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(notification => notification.RecipientUserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ScheduleReview>()
            .WithMany()
            .HasForeignKey(notification => new { notification.SchoolId, notification.SourceReviewId })
            .HasPrincipalKey(review => new { review.SchoolId, review.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ScheduleException>()
            .WithMany()
            .HasForeignKey(notification => new { notification.SchoolId, notification.SourceExceptionId })
            .HasPrincipalKey(exception => new { exception.SchoolId, exception.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("notification_preferences", "app");
        builder.HasKey(preference => new { preference.SchoolId, preference.UserId });
        builder.Property(preference => preference.SchoolId).HasColumnName("school_id");
        builder.Property(preference => preference.UserId).HasColumnName("user_id");
        builder.Property(preference => preference.ScheduleSubmitted)
            .HasColumnName("schedule_submitted")
            .HasDefaultValue(true);
        builder.Property(preference => preference.ScheduleApproved)
            .HasColumnName("schedule_approved")
            .HasDefaultValue(true);
        builder.Property(preference => preference.ScheduleChangesRequested)
            .HasColumnName("schedule_changes_requested")
            .HasDefaultValue(true);
        builder.Property(preference => preference.SchedulePublished)
            .HasColumnName("schedule_published")
            .HasDefaultValue(true);
        builder.Property(preference => preference.EmailEnabled)
            .HasColumnName("email_enabled")
            .HasDefaultValue(false);
        builder.Property(preference => preference.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");
        builder.Property(preference => preference.UpdatedAt)
            .HasColumnName("updated_at")
            .HasDefaultValueSql("now()");
        builder.HasOne<School>()
            .WithMany()
            .HasForeignKey(preference => preference.SchoolId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(preference => preference.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
