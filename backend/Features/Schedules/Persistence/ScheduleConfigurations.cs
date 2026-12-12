using ClassPilot.Api.Features.Schedules.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Schedules.Persistence;

public sealed class ScheduleVersionConfiguration : IEntityTypeConfiguration<ScheduleVersion>
{
    public void Configure(EntityTypeBuilder<ScheduleVersion> builder)
    {
        builder.ToTable("schedule_versions", "app");
        builder.HasKey(version => version.Id);
        builder.Property(version => version.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(version => version.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(version => version.SchoolId).HasColumnName("school_id");
        builder.Property(version => version.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(version => version.VersionNumber).HasColumnName("version_number");
        builder.Property(version => version.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("draft");
        builder.Property(version => version.Revision).HasColumnName("revision").HasDefaultValue(1);
        builder.Property(version => version.InputRevision).HasColumnName("input_revision");
        builder.Property(version => version.Seed).HasColumnName("seed");
        builder.Property(version => version.GenerationMetadata).HasColumnName("generation_metadata")
            .HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb");
        builder.Property(version => version.CreatedBy).HasColumnName("created_by");
        builder.Property(version => version.PublishedAt).HasColumnName("published_at");
        builder.Property(version => version.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(version => version.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(version => version.Uuid).IsUnique();
        builder.HasIndex(version => new { version.AcademicTermId, version.VersionNumber }).IsUnique();
        builder.HasAlternateKey(version => new { version.SchoolId, version.Id });
        builder.HasOne<ClassPilot.Api.Features.Schools.Entities.AcademicTerm>()
            .WithMany()
            .HasForeignKey(version => new { version.SchoolId, version.AcademicTermId })
            .HasPrincipalKey(term => new { term.SchoolId, term.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ScheduleEntryConfiguration : IEntityTypeConfiguration<ScheduleEntry>
{
    public void Configure(EntityTypeBuilder<ScheduleEntry> builder)
    {
        builder.ToTable("schedule_entries", "app");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(entry => entry.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(entry => entry.SchoolId).HasColumnName("school_id");
        builder.Property(entry => entry.ScheduleVersionId).HasColumnName("schedule_version_id");
        builder.Property(entry => entry.TeachingAssignmentId).HasColumnName("teaching_assignment_id");
        builder.Property(entry => entry.RoomId).HasColumnName("room_id");
        builder.Property(entry => entry.ScheduleTimeSlotId).HasColumnName("schedule_time_slot_id");
        builder.Property(entry => entry.MeetingIndex).HasColumnName("meeting_index");
        builder.Property(entry => entry.DayOfWeek).HasColumnName("day_of_week");
        builder.Property(entry => entry.StartsAtMinute).HasColumnName("starts_at_minute");
        builder.Property(entry => entry.EndsAtMinute).HasColumnName("ends_at_minute");
        builder.Property(entry => entry.IsLocked).HasColumnName("is_locked").HasDefaultValue(false);
        builder.Property(entry => entry.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(entry => entry.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(entry => entry.Uuid).IsUnique();
        builder.HasIndex(entry => new { entry.ScheduleVersionId, entry.TeachingAssignmentId, entry.MeetingIndex }).IsUnique();
        builder.HasAlternateKey(entry => new { entry.SchoolId, entry.Id });
        builder.HasAlternateKey(entry => new { entry.SchoolId, entry.ScheduleVersionId, entry.Id });
        builder.HasOne(entry => entry.ScheduleVersion).WithMany(version => version.Entries)
            .HasForeignKey(entry => new { entry.SchoolId, entry.ScheduleVersionId })
            .HasPrincipalKey(version => new { version.SchoolId, version.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(entry => entry.TeachingAssignment).WithMany()
            .HasForeignKey(entry => new { entry.SchoolId, entry.TeachingAssignmentId })
            .HasPrincipalKey(assignment => new { assignment.SchoolId, assignment.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(entry => entry.Room).WithMany()
            .HasForeignKey(entry => new { entry.SchoolId, entry.RoomId })
            .HasPrincipalKey(room => new { room.SchoolId, room.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(entry => entry.ScheduleTimeSlot).WithMany()
            .HasForeignKey(entry => new { entry.SchoolId, entry.ScheduleTimeSlotId })
            .HasPrincipalKey(slot => new { slot.SchoolId, slot.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ScheduleResourceBookingConfiguration : IEntityTypeConfiguration<ScheduleResourceBooking>
{
    public void Configure(EntityTypeBuilder<ScheduleResourceBooking> builder)
    {
        builder.HasKey(booking => new { booking.ScheduleEntryId, booking.ResourceKind, booking.ResourceId });
        builder.Property(booking => booking.ScheduleVersionId).HasColumnName("schedule_version_id");
        builder.Property(booking => booking.SchoolId).HasColumnName("school_id");
        builder.Property(booking => booking.ScheduleEntryId).HasColumnName("schedule_entry_id");
        builder.Property(booking => booking.ResourceKind).HasColumnName("resource_kind").HasMaxLength(30);
        builder.Property(booking => booking.ResourceId).HasColumnName("resource_id");
        builder.Property(booking => booking.DayOfWeek).HasColumnName("day_of_week");
        builder.Property(booking => booking.MinuteRange).HasColumnName("minute_range").HasColumnType("int4range");
        builder.HasOne(booking => booking.ScheduleVersion).WithMany()
            .HasForeignKey(booking => new { booking.SchoolId, booking.ScheduleVersionId })
            .HasPrincipalKey(version => new { version.SchoolId, version.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(booking => booking.ScheduleEntry).WithMany()
            .HasForeignKey(booking => new { booking.SchoolId, booking.ScheduleVersionId, booking.ScheduleEntryId })
            .HasPrincipalKey(entry => new { entry.SchoolId, entry.ScheduleVersionId, entry.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.ToTable("schedule_resource_bookings", "app", table =>
        {
            table.HasCheckConstraint("ck_schedule_resource_bookings_resource_kind", "resource_kind in ('teacher', 'section', 'learning_group', 'room')");
            table.HasCheckConstraint("ck_schedule_resource_bookings_day_of_week", "day_of_week between 1 and 6");
        });
    }
}

public sealed class ScheduleReviewConfiguration : IEntityTypeConfiguration<ScheduleReview>
{
    public void Configure(EntityTypeBuilder<ScheduleReview> builder)
    {
        builder.ToTable("schedule_reviews", "app");
        builder.HasKey(review => review.Id);
        builder.Property(review => review.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(review => review.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(review => review.SchoolId).HasColumnName("school_id");
        builder.Property(review => review.ScheduleVersionId).HasColumnName("schedule_version_id");
        builder.Property(review => review.ReviewerUserId).HasColumnName("reviewer_user_id");
        builder.Property(review => review.Action).HasColumnName("action").HasMaxLength(30).IsRequired();
        builder.Property(review => review.Comment).HasColumnName("comment").HasMaxLength(2000);
        builder.Property(review => review.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasIndex(review => review.Uuid).IsUnique();
        builder.HasAlternateKey(review => new { review.SchoolId, review.Id });
        builder.HasOne(review => review.ScheduleVersion).WithMany()
            .HasForeignKey(review => new { review.SchoolId, review.ScheduleVersionId })
            .HasPrincipalKey(version => new { version.SchoolId, version.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
