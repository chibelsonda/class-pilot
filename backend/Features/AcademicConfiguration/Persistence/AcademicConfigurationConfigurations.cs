using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.AcademicConfiguration.Persistence;

public sealed class GradeLevelConfiguration : IEntityTypeConfiguration<GradeLevel>
{
    public void Configure(EntityTypeBuilder<GradeLevel> builder)
    {
        builder.ToTable("grade_levels", "app", table =>
            table.HasCheckConstraint("ck_grade_levels_grade_number", "grade_number BETWEEN 7 AND 12"));
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.GradeNumber).HasColumnName("grade_number");
        builder.Property(item => item.Label).HasColumnName("label").HasMaxLength(80).IsRequired();
        builder.Property(item => item.Stage).HasColumnName("stage").HasMaxLength(30).IsRequired();
        builder.Property(item => item.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(item => item.ArchivedAt).HasColumnName("archived_at");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.SchoolId, item.GradeNumber }).IsUnique();
        builder.HasAlternateKey(item => new { item.SchoolId, item.Id });
        builder.HasOne(item => item.School).WithMany(school => school.GradeLevels)
            .HasForeignKey(item => item.SchoolId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CurriculumConfiguration : IEntityTypeConfiguration<Curriculum>
{
    public void Configure(EntityTypeBuilder<Curriculum> builder)
    {
        builder.ToTable("curricula", "app");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(item => item.Description).HasColumnName("description");
        builder.Property(item => item.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(item => item.ArchivedAt).HasColumnName("archived_at");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.SchoolId, item.Name }).IsUnique();
        builder.HasAlternateKey(item => new { item.SchoolId, item.Id });
    }
}

public sealed class CurriculumVersionConfiguration : IEntityTypeConfiguration<CurriculumVersion>
{
    public void Configure(EntityTypeBuilder<CurriculumVersion> builder)
    {
        builder.ToTable("curriculum_versions", "app");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.CurriculumId).HasColumnName("curriculum_id");
        builder.Property(item => item.VersionLabel).HasColumnName("version_label").HasMaxLength(80).IsRequired();
        builder.Property(item => item.EffectiveFrom).HasColumnName("effective_from");
        builder.Property(item => item.EffectiveTo).HasColumnName("effective_to");
        builder.Property(item => item.VerificationStatus).HasColumnName("verification_status").HasMaxLength(30).IsRequired();
        builder.Property(item => item.PolicyReference).HasColumnName("policy_reference");
        builder.Property(item => item.ReviewDecision).HasColumnName("review_decision").HasMaxLength(20);
        builder.Property(item => item.ReviewedByUserId).HasColumnName("reviewed_by_user_id");
        builder.Property(item => item.ReviewedAt).HasColumnName("reviewed_at");
        builder.Property(item => item.ReviewNotes).HasColumnName("review_notes").HasMaxLength(1000);
        builder.Property(item => item.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.CurriculumId, item.VersionLabel }).IsUnique();
        builder.HasIndex(item => item.CurriculumId).IsUnique().HasFilter("is_active");
        builder.HasAlternateKey(item => new { item.SchoolId, item.Id });
        builder.HasOne(item => item.Curriculum).WithMany(item => item.Versions)
            .HasForeignKey(item => new { item.SchoolId, item.CurriculumId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ClassPilot.Api.Features.Auth.Entities.User>()
            .WithMany().HasForeignKey(item => item.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("curriculum_versions", "app", table =>
        {
            table.HasCheckConstraint("ck_curriculum_versions_review_metadata",
                "(review_decision IS NULL AND reviewed_by_user_id IS NULL AND reviewed_at IS NULL AND review_notes IS NULL) OR (review_decision IS NOT NULL AND reviewed_by_user_id IS NOT NULL AND reviewed_at IS NOT NULL AND review_notes IS NOT NULL)");
            table.HasCheckConstraint("ck_curriculum_versions_review_decision",
                "review_decision IS NULL OR review_decision IN ('approved', 'rejected')");
            table.HasCheckConstraint("ck_curriculum_versions_review_notes",
                "review_notes IS NULL OR length(trim(review_notes)) BETWEEN 10 AND 1000");
            table.HasCheckConstraint("ck_curriculum_versions_verified_review",
                "verification_status <> 'verified' OR review_decision = 'approved'");
        });
    }
}

public sealed class CurriculumRequirementConfiguration : IEntityTypeConfiguration<CurriculumRequirement>
{
    public void Configure(EntityTypeBuilder<CurriculumRequirement> builder)
    {
        builder.ToTable("curriculum_requirements", "app");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.CurriculumVersionId).HasColumnName("curriculum_version_id");
        builder.Property(item => item.SubjectId).HasColumnName("subject_id");
        builder.Property(item => item.GradeLevelId).HasColumnName("grade_level_id");
        builder.Property(item => item.RequiredInstructionalMinutes).HasColumnName("required_instructional_minutes");
        builder.Property(item => item.MeetingsPerWeek).HasColumnName("meetings_per_week");
        builder.Property(item => item.MeetingDurationMinutes).HasColumnName("meeting_duration_minutes");
        builder.Property(item => item.ConsecutivePeriods).HasColumnName("consecutive_periods").HasDefaultValue((short)1);
        builder.Property(item => item.RequiredRoomType).HasColumnName("required_room_type");
        builder.Property(item => item.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(item => item.ArchivedAt).HasColumnName("archived_at");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.CurriculumVersionId, item.SubjectId, item.GradeLevelId }).IsUnique();
        builder.HasAlternateKey(item => new { item.SchoolId, item.Id });
        builder.HasOne(item => item.CurriculumVersion).WithMany(item => item.Requirements)
            .HasForeignKey(item => new { item.SchoolId, item.CurriculumVersionId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.Subject).WithMany()
            .HasForeignKey(item => new { item.SchoolId, item.SubjectId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.GradeLevel).WithMany()
            .HasForeignKey(item => new { item.SchoolId, item.GradeLevelId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
