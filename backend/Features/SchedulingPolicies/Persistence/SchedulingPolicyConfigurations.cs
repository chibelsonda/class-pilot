using ClassPilot.Api.Features.SchedulingPolicies.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.SchedulingPolicies.Persistence;

public sealed class SchedulingPolicyProfileConfiguration : IEntityTypeConfiguration<SchedulingPolicyProfile>
{
    public void Configure(EntityTypeBuilder<SchedulingPolicyProfile> builder)
    {
        builder.ToTable("scheduling_policy_profiles", "app");
        builder.HasKey(profile => profile.Id);
        builder.Property(profile => profile.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(profile => profile.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(profile => profile.SchoolId).HasColumnName("school_id");
        builder.Property(profile => profile.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
        builder.Property(profile => profile.OptimizationPreset).HasColumnName("optimization_preset")
            .HasMaxLength(30).HasDefaultValue("balanced");
        builder.Property(profile => profile.MaxConsecutivePeriods).HasColumnName("max_consecutive_periods").HasDefaultValue((short)4);
        builder.Property(profile => profile.MinimizeTeacherGapsWeight).HasColumnName("minimize_teacher_gaps_weight").HasDefaultValue((short)70);
        builder.Property(profile => profile.MinimizeSectionGapsWeight).HasColumnName("minimize_section_gaps_weight").HasDefaultValue((short)70);
        builder.Property(profile => profile.DistributeSubjectsWeight).HasColumnName("distribute_subjects_weight").HasDefaultValue((short)80);
        builder.Property(profile => profile.MinimizeRoomTransfersWeight).HasColumnName("minimize_room_transfers_weight").HasDefaultValue((short)40);
        builder.Property(profile => profile.PreferredPeriodsWeight).HasColumnName("preferred_periods_weight").HasDefaultValue((short)60);
        builder.Property(profile => profile.ReduceConsecutiveWeight).HasColumnName("reduce_consecutive_weight").HasDefaultValue((short)60);
        builder.Property(profile => profile.DesignatedRoomsWeight).HasColumnName("designated_rooms_weight").HasDefaultValue((short)50);
        builder.Property(profile => profile.BalanceEarlyLateWeight).HasColumnName("balance_early_late_weight").HasDefaultValue((short)35);
        builder.Property(profile => profile.PreserveExistingWeight).HasColumnName("preserve_existing_weight").HasDefaultValue((short)90);
        builder.Property(profile => profile.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(profile => profile.ArchivedAt).HasColumnName("archived_at");
        builder.Property(profile => profile.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(profile => profile.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(profile => profile.Uuid).IsUnique();
        builder.HasIndex(profile => new { profile.SchoolId, profile.Name }).IsUnique()
            .HasFilter("archived_at is null");
        builder.HasAlternateKey(profile => new { profile.SchoolId, profile.Id });
    }
}

public sealed class AcademicTermPolicyProfileConfiguration : IEntityTypeConfiguration<AcademicTermPolicyProfile>
{
    public void Configure(EntityTypeBuilder<AcademicTermPolicyProfile> builder)
    {
        builder.ToTable("academic_term_policy_profiles", "app");
        builder.HasKey(assignment => assignment.AcademicTermId);
        builder.Property(assignment => assignment.SchoolId).HasColumnName("school_id");
        builder.Property(assignment => assignment.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(assignment => assignment.PolicyProfileId).HasColumnName("policy_profile_id");
        builder.Property(assignment => assignment.AssignedBy).HasColumnName("assigned_by");
        builder.Property(assignment => assignment.AssignedAt).HasColumnName("assigned_at").HasDefaultValueSql("now()");
        builder.HasOne<ClassPilot.Api.Features.Schools.Entities.AcademicTerm>()
            .WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.AcademicTermId })
            .HasPrincipalKey(term => new { term.SchoolId, term.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<SchedulingPolicyProfile>()
            .WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.PolicyProfileId })
            .HasPrincipalKey(profile => new { profile.SchoolId, profile.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
