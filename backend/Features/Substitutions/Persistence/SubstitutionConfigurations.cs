using ClassPilot.Api.Features.Substitutions.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Substitutions.Persistence;

public sealed class TeacherAbsenceConfiguration : IEntityTypeConfiguration<TeacherAbsence>
{
    public void Configure(EntityTypeBuilder<TeacherAbsence> builder)
    {
        builder.ToTable("teacher_absences", "app", table =>
        {
            table.HasCheckConstraint("ck_teacher_absences_category", "category in ('sick', 'personal', 'official_business', 'emergency', 'other')");
            table.HasCheckConstraint("ck_teacher_absences_status", "status in ('pending', 'approved', 'rejected', 'cancelled')");
            table.HasCheckConstraint("ck_teacher_absences_reason", "length(trim(reason)) between 3 and 500");
        });
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(item => item.TeacherId).HasColumnName("teacher_id");
        builder.Property(item => item.AbsenceDate).HasColumnName("absence_date");
        builder.Property(item => item.Category).HasColumnName("category").HasMaxLength(30).IsRequired();
        builder.Property(item => item.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
        builder.Property(item => item.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("pending");
        builder.Property(item => item.SubmittedBy).HasColumnName("submitted_by");
        builder.Property(item => item.ReviewedBy).HasColumnName("reviewed_by");
        builder.Property(item => item.ReviewedAt).HasColumnName("reviewed_at");
        builder.Property(item => item.ReviewNote).HasColumnName("review_note").HasMaxLength(500);
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.TeacherId, item.AbsenceDate }).IsUnique().HasFilter("status in ('pending', 'approved')");
        builder.HasIndex(item => new { item.SchoolId, item.AbsenceDate, item.Status });
        builder.HasOne(item => item.School).WithMany().HasForeignKey(item => item.SchoolId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.AcademicTerm).WithMany().HasForeignKey(item => new { item.SchoolId, item.AcademicTermId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Teacher).WithMany().HasForeignKey(item => new { item.SchoolId, item.TeacherId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ScheduleExceptionConfiguration : IEntityTypeConfiguration<ScheduleException>
{
    public void Configure(EntityTypeBuilder<ScheduleException> builder)
    {
        builder.ToTable("schedule_exceptions", "app", table =>
        {
            table.HasCheckConstraint("ck_schedule_exceptions_type", "exception_type in ('substitution', 'room_change', 'cancellation')");
            table.HasCheckConstraint("ck_schedule_exceptions_status", "status in ('pending', 'approved', 'rejected', 'cancelled')");
            table.HasCheckConstraint("ck_schedule_exceptions_reason", "length(trim(reason)) between 3 and 500");
            table.HasCheckConstraint("ck_schedule_exceptions_requirements", "(exception_type = 'substitution' and teacher_absence_id is not null) or (exception_type = 'room_change' and replacement_room_id is not null and teacher_absence_id is null) or (exception_type = 'cancellation' and replacement_room_id is null)");
        });
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.ScheduleEntryId).HasColumnName("schedule_entry_id");
        builder.Property(item => item.TeacherAbsenceId).HasColumnName("teacher_absence_id");
        builder.Property(item => item.OccurrenceDate).HasColumnName("occurrence_date");
        builder.Property(item => item.ExceptionType).HasColumnName("exception_type").HasMaxLength(30).IsRequired();
        builder.Property(item => item.ReplacementRoomId).HasColumnName("replacement_room_id");
        builder.Property(item => item.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("pending");
        builder.Property(item => item.Reason).HasColumnName("reason").HasMaxLength(500).IsRequired();
        builder.Property(item => item.CreatedBy).HasColumnName("created_by");
        builder.Property(item => item.ReviewedBy).HasColumnName("reviewed_by");
        builder.Property(item => item.ReviewedAt).HasColumnName("reviewed_at");
        builder.Property(item => item.ReviewNote).HasColumnName("review_note").HasMaxLength(500);
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.ScheduleEntryId, item.OccurrenceDate }).IsUnique().HasFilter("status in ('pending', 'approved')");
        builder.HasIndex(item => new { item.SchoolId, item.OccurrenceDate, item.Status });
        builder.HasOne(item => item.ScheduleEntry).WithMany().HasForeignKey(item => new { item.SchoolId, item.ScheduleEntryId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.TeacherAbsence).WithMany().HasForeignKey(item => new { item.SchoolId, item.TeacherAbsenceId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ReplacementRoom).WithMany().HasForeignKey(item => new { item.SchoolId, item.ReplacementRoomId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SubstitutionAssignmentConfiguration : IEntityTypeConfiguration<SubstitutionAssignment>
{
    public void Configure(EntityTypeBuilder<SubstitutionAssignment> builder)
    {
        builder.ToTable("substitution_assignments", "app");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.ScheduleExceptionId).HasColumnName("schedule_exception_id");
        builder.Property(item => item.AbsentTeacherId).HasColumnName("absent_teacher_id");
        builder.Property(item => item.SubstituteTeacherId).HasColumnName("substitute_teacher_id");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.SchoolId, item.SubstituteTeacherId, item.ScheduleExceptionId });
        builder.HasOne(item => item.ScheduleException).WithMany(exception => exception.SubstitutionAssignments).HasForeignKey(item => new { item.SchoolId, item.ScheduleExceptionId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.AbsentTeacher).WithMany().HasForeignKey(item => new { item.SchoolId, item.AbsentTeacherId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SubstituteTeacher).WithMany().HasForeignKey(item => new { item.SchoolId, item.SubstituteTeacherId }).HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("substitution_assignments", "app", table =>
            table.HasCheckConstraint("ck_substitution_assignments_different_teachers", "absent_teacher_id <> substitute_teacher_id"));
    }
}
