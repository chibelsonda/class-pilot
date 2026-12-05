using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.SchedulingInputs.Persistence;

public sealed class LearningGroupConfiguration : IEntityTypeConfiguration<LearningGroup>
{
    public void Configure(EntityTypeBuilder<LearningGroup> builder)
    {
        builder.ToTable("learning_groups", "app");
        builder.HasKey(group => group.Id);
        builder.Property(group => group.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(group => group.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(group => group.SchoolId).HasColumnName("school_id");
        builder.Property(group => group.SchoolYearId).HasColumnName("school_year_id");
        builder.Property(group => group.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(group => group.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(group => group.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
        builder.Property(group => group.GroupType).HasColumnName("group_type").HasMaxLength(30).IsRequired();
        builder.Property(group => group.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(group => group.ArchivedAt).HasColumnName("archived_at");
        builder.Property(group => group.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(group => group.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(group => group.Uuid).IsUnique();
        builder.HasIndex(group => new { group.SchoolYearId, group.Code }).IsUnique();
        builder.HasAlternateKey(group => new { group.SchoolId, group.Id });
        builder.HasAlternateKey(group => new { group.SchoolId, group.SchoolYearId, group.Id });
        builder.HasOne(group => group.SchoolYear).WithMany()
            .HasForeignKey(group => new { group.SchoolId, group.SchoolYearId })
            .HasPrincipalKey(year => new { year.SchoolId, year.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(group => group.AcademicTerm).WithMany()
            .HasForeignKey(group => new { group.SchoolId, group.SchoolYearId, group.AcademicTermId })
            .HasPrincipalKey(term => new { term.SchoolId, term.SchoolYearId, term.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class LearningGroupSectionConfiguration : IEntityTypeConfiguration<LearningGroupSection>
{
    public void Configure(EntityTypeBuilder<LearningGroupSection> builder)
    {
        builder.ToTable("learning_group_sections", "app");
        builder.HasKey(item => new { item.LearningGroupId, item.SectionId });
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.SchoolYearId).HasColumnName("school_year_id");
        builder.Property(item => item.LearningGroupId).HasColumnName("learning_group_id");
        builder.Property(item => item.SectionId).HasColumnName("section_id");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasOne<LearningGroup>().WithMany()
            .HasForeignKey(item => new { item.SchoolId, item.SchoolYearId, item.LearningGroupId })
            .HasPrincipalKey(group => new { group.SchoolId, group.SchoolYearId, group.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ClassPilot.Api.Features.Sections.Entities.Section>().WithMany()
            .HasForeignKey(item => new { item.SchoolId, item.SchoolYearId, item.SectionId })
            .HasPrincipalKey(section => new { section.SchoolId, section.SchoolYearId, section.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ScheduleShiftConfiguration : IEntityTypeConfiguration<ScheduleShift>
{
    public void Configure(EntityTypeBuilder<ScheduleShift> builder)
    {
        builder.ToTable("schedule_shifts", "app");
        builder.HasKey(shift => shift.Id);
        builder.Property(shift => shift.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(shift => shift.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(shift => shift.SchoolId).HasColumnName("school_id");
        builder.Property(shift => shift.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(shift => shift.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.Property(shift => shift.Code).HasColumnName("code").HasMaxLength(30).IsRequired();
        builder.Property(shift => shift.StartsAtMinute).HasColumnName("starts_at_minute");
        builder.Property(shift => shift.EndsAtMinute).HasColumnName("ends_at_minute");
        builder.Property(shift => shift.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(shift => shift.ArchivedAt).HasColumnName("archived_at");
        builder.Property(shift => shift.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(shift => shift.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(shift => shift.Uuid).IsUnique();
        builder.HasIndex(shift => new { shift.AcademicTermId, shift.Code }).IsUnique();
        builder.HasAlternateKey(shift => new { shift.SchoolId, shift.AcademicTermId, shift.Id });
        builder.HasOne(shift => shift.AcademicTerm).WithMany()
            .HasForeignKey(shift => new { shift.SchoolId, shift.AcademicTermId })
            .HasPrincipalKey(term => new { term.SchoolId, term.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ScheduleTimeSlotConfiguration : IEntityTypeConfiguration<ScheduleTimeSlot>
{
    public void Configure(EntityTypeBuilder<ScheduleTimeSlot> builder)
    {
        builder.ToTable("schedule_time_slots", "app");
        builder.HasKey(slot => slot.Id);
        builder.Property(slot => slot.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(slot => slot.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(slot => slot.SchoolId).HasColumnName("school_id");
        builder.Property(slot => slot.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(slot => slot.ShiftId).HasColumnName("shift_id");
        builder.Property(slot => slot.DayOfWeek).HasColumnName("day_of_week");
        builder.Property(slot => slot.Sequence).HasColumnName("sequence");
        builder.Property(slot => slot.Label).HasColumnName("label").HasMaxLength(80).IsRequired();
        builder.Property(slot => slot.StartsAtMinute).HasColumnName("starts_at_minute");
        builder.Property(slot => slot.EndsAtMinute).HasColumnName("ends_at_minute");
        builder.Property(slot => slot.SlotType).HasColumnName("slot_type").HasMaxLength(20).HasDefaultValue("instructional");
        builder.Property(slot => slot.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(slot => slot.ArchivedAt).HasColumnName("archived_at");
        builder.Property(slot => slot.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(slot => slot.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(slot => slot.Uuid).IsUnique();
        builder.HasIndex(slot => new { slot.ShiftId, slot.DayOfWeek, slot.Sequence }).IsUnique();
        builder.HasAlternateKey(slot => new { slot.SchoolId, slot.Id });
        builder.HasOne(slot => slot.Shift).WithMany(shift => shift.TimeSlots)
            .HasForeignKey(slot => new { slot.SchoolId, slot.AcademicTermId, slot.ShiftId })
            .HasPrincipalKey(shift => new { shift.SchoolId, shift.AcademicTermId, shift.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SectionShiftAssignmentConfiguration : IEntityTypeConfiguration<SectionShiftAssignment>
{
    public void Configure(EntityTypeBuilder<SectionShiftAssignment> builder)
    {
        builder.ToTable("section_shift_assignments", "app");
        builder.HasKey(assignment => new { assignment.AcademicTermId, assignment.SectionId });
        builder.Property(assignment => assignment.SchoolId).HasColumnName("school_id");
        builder.Property(assignment => assignment.SchoolYearId).HasColumnName("school_year_id");
        builder.Property(assignment => assignment.SchoolYearId).HasColumnName("school_year_id");
        builder.Property(assignment => assignment.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(assignment => assignment.SectionId).HasColumnName("section_id");
        builder.Property(assignment => assignment.ShiftId).HasColumnName("shift_id");
        builder.Property(assignment => assignment.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasOne(assignment => assignment.Shift)
            .WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.AcademicTermId, assignment.ShiftId })
            .HasPrincipalKey(shift => new { shift.SchoolId, shift.AcademicTermId, shift.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ClassPilot.Api.Features.Sections.Entities.Section>()
            .WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.SchoolYearId, assignment.SectionId })
            .HasPrincipalKey(section => new { section.SchoolId, section.SchoolYearId, section.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TeacherAvailabilityWindowConfiguration : IEntityTypeConfiguration<TeacherAvailabilityWindow>
{
    public void Configure(EntityTypeBuilder<TeacherAvailabilityWindow> builder)
    {
        builder.ToTable("teacher_availability_windows", "app");
        builder.HasKey(window => window.Id);
        builder.Property(window => window.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(window => window.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(window => window.SchoolId).HasColumnName("school_id");
        builder.Property(window => window.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(window => window.TeacherId).HasColumnName("teacher_id");
        builder.Property(window => window.DayOfWeek).HasColumnName("day_of_week");
        builder.Property(window => window.StartsAtMinute).HasColumnName("starts_at_minute");
        builder.Property(window => window.EndsAtMinute).HasColumnName("ends_at_minute");
        builder.Property(window => window.AvailabilityType).HasColumnName("availability_type").HasMaxLength(20).HasDefaultValue("available");
        builder.Property(window => window.Note).HasColumnName("note").HasMaxLength(250);
        builder.Property(window => window.ArchivedAt).HasColumnName("archived_at");
        builder.Property(window => window.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(window => window.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(window => window.Uuid).IsUnique();
        builder.HasOne(window => window.Teacher).WithMany()
            .HasForeignKey(window => new { window.SchoolId, window.TeacherId })
            .HasPrincipalKey(teacher => new { teacher.SchoolId, teacher.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TeachingAssignmentConfiguration : IEntityTypeConfiguration<TeachingAssignment>
{
    public void Configure(EntityTypeBuilder<TeachingAssignment> builder)
    {
        builder.ToTable("teaching_assignments", "app");
        builder.HasKey(assignment => assignment.Id);
        builder.Property(assignment => assignment.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(assignment => assignment.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(assignment => assignment.SchoolId).HasColumnName("school_id");
        builder.Property(assignment => assignment.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(assignment => assignment.TeacherId).HasColumnName("teacher_id");
        builder.Property(assignment => assignment.SubjectId).HasColumnName("subject_id");
        builder.Property(assignment => assignment.SectionId).HasColumnName("section_id");
        builder.Property(assignment => assignment.LearningGroupId).HasColumnName("learning_group_id");
        builder.Property(assignment => assignment.MeetingsPerWeek).HasColumnName("meetings_per_week");
        builder.Property(assignment => assignment.MeetingDurationMinutes).HasColumnName("meeting_duration_minutes");
        builder.Property(assignment => assignment.RequiredInstructionalMinutes).HasColumnName("required_instructional_minutes");
        builder.Property(assignment => assignment.ConsecutivePeriods).HasColumnName("consecutive_periods").HasDefaultValue((short)1);
        builder.Property(assignment => assignment.RequiredRoomType).HasColumnName("required_room_type").HasMaxLength(100);
        builder.Property(assignment => assignment.PreferredRoomId).HasColumnName("preferred_room_id");
        builder.Property(assignment => assignment.IsLocked).HasColumnName("is_locked");
        builder.Property(assignment => assignment.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(assignment => assignment.ArchivedAt).HasColumnName("archived_at");
        builder.Property(assignment => assignment.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(assignment => assignment.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(assignment => assignment.Uuid).IsUnique();
        builder.HasIndex(assignment => new
            {
                assignment.SchoolId,
                assignment.AcademicTermId,
                assignment.SubjectId,
                assignment.SectionId
            })
            .IsUnique()
            .HasDatabaseName("ux_teaching_assignments_active_section")
            .HasFilter("section_id IS NOT NULL AND is_active = true AND archived_at IS NULL");
        builder.HasIndex(assignment => new
            {
                assignment.SchoolId,
                assignment.AcademicTermId,
                assignment.SubjectId,
                assignment.LearningGroupId
            })
            .IsUnique()
            .HasDatabaseName("ux_teaching_assignments_active_learning_group")
            .HasFilter("learning_group_id IS NOT NULL AND is_active = true AND archived_at IS NULL");
        builder.HasAlternateKey(assignment => new { assignment.SchoolId, assignment.Id });
        builder.HasOne(assignment => assignment.Teacher).WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.TeacherId })
            .HasPrincipalKey(teacher => new { teacher.SchoolId, teacher.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(assignment => assignment.Subject).WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.SubjectId })
            .HasPrincipalKey(subject => new { subject.SchoolId, subject.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(assignment => assignment.Section).WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.SchoolYearId, assignment.SectionId })
            .HasPrincipalKey(section => new { section.SchoolId, section.SchoolYearId, section.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(assignment => assignment.LearningGroup).WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.SchoolYearId, assignment.LearningGroupId })
            .HasPrincipalKey(group => new { group.SchoolId, group.SchoolYearId, group.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(assignment => assignment.PreferredRoom).WithMany()
            .HasForeignKey(assignment => new { assignment.SchoolId, assignment.PreferredRoomId })
            .HasPrincipalKey(room => new { room.SchoolId, room.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkloadPolicyVersionConfiguration : IEntityTypeConfiguration<WorkloadPolicyVersion>
{
    public void Configure(EntityTypeBuilder<WorkloadPolicyVersion> builder)
    {
        builder.ToTable("workload_policy_versions", "app");
        builder.HasKey(policy => policy.Id);
        builder.Property(policy => policy.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(policy => policy.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(policy => policy.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
        builder.Property(policy => policy.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(policy => policy.OrdinaryDailyMinutes).HasColumnName("ordinary_daily_minutes");
        builder.Property(policy => policy.OrdinaryWeeklyMinutes).HasColumnName("ordinary_weekly_minutes");
        builder.Property(policy => policy.OverloadDailyCeilingMinutes).HasColumnName("overload_daily_ceiling_minutes");
        builder.Property(policy => policy.OverloadWeeklyCeilingMinutes).HasColumnName("overload_weekly_ceiling_minutes");
        builder.Property(policy => policy.WorkdayMinutes).HasColumnName("workday_minutes");
        builder.Property(policy => policy.ClassAdvisingDailyMinutes).HasColumnName("class_advising_daily_minutes");
        builder.Property(policy => policy.SourceReference).HasColumnName("source_reference").HasMaxLength(500).IsRequired();
        builder.Property(policy => policy.SourceUrl).HasColumnName("source_url").HasMaxLength(500).IsRequired();
        builder.Property(policy => policy.ImplementationSourceUrl).HasColumnName("implementation_source_url").HasMaxLength(500).IsRequired();
        builder.Property(policy => policy.ReviewedOn).HasColumnName("reviewed_on");
        builder.Property(policy => policy.EffectiveFrom).HasColumnName("effective_from");
        builder.Property(policy => policy.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasIndex(policy => policy.Uuid).IsUnique();
        builder.HasIndex(policy => policy.Code).IsUnique();
        builder.HasData(new WorkloadPolicyVersion
        {
            Id = 1,
            Uuid = new Guid("f6dc8c9c-5f9d-4eb8-9f5f-6cf6a8b6c7e2"),
            Code = "deped_do_005_2024",
            Title = "DepEd public-school teacher workload under DO 005, s. 2024",
            OrdinaryDailyMinutes = 360,
            OrdinaryWeeklyMinutes = 1800,
            OverloadDailyCeilingMinutes = 480,
            OverloadWeeklyCeilingMinutes = 2400,
            WorkdayMinutes = 480,
            ClassAdvisingDailyMinutes = 60,
            SourceReference = "DepEd Order No. 005, s. 2024 and DepEd Memorandum No. 053, s. 2024",
            SourceUrl = "https://www.deped.gov.ph/wp-content/uploads/DO_s2024_005.pdf",
            ImplementationSourceUrl = "https://www.deped.gov.ph/wp-content/uploads/DM_s2024_053.pdf",
            ReviewedOn = new DateOnly(2026, 12, 2),
            EffectiveFrom = new DateOnly(2024, 4, 29),
            CreatedAt = new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
