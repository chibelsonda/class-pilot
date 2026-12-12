using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.SchedulingJobs.Entities;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.SchedulingJobs.Persistence;

public sealed class ScheduleGenerationJobConfiguration : IEntityTypeConfiguration<ScheduleGenerationJob>
{
    public void Configure(EntityTypeBuilder<ScheduleGenerationJob> builder)
    {
        builder.ToTable("schedule_generation_jobs", "app", table =>
        {
            table.HasCheckConstraint("ck_generation_jobs_status", "status IN ('queued', 'leased', 'result_ready', 'completed', 'infeasible', 'timed_out', 'cancelled', 'failed')");
            table.HasCheckConstraint("ck_generation_jobs_scope", "regeneration_scope IN ('full', 'teacher', 'section')");
            table.HasCheckConstraint("ck_generation_jobs_inputs", "time_limit_ms BETWEEN 1000 AND 300000 AND expected_meeting_count BETWEEN 1 AND 10000 AND attempt_count BETWEEN 0 AND 10 AND max_attempts BETWEEN 1 AND 10");
        });
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.AcademicTermId).HasColumnName("academic_term_id");
        builder.Property(item => item.RequestedByUserId).HasColumnName("requested_by_user_id");
        builder.Property(item => item.IdempotencyKey).HasColumnName("idempotency_key");
        builder.Property(item => item.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("queued");
        builder.Property(item => item.SolverKind).HasColumnName("solver_kind").HasMaxLength(50).HasDefaultValue("ortools_cp_sat");
        builder.Property(item => item.Seed).HasColumnName("seed");
        builder.Property(item => item.TimeLimitMs).HasColumnName("time_limit_ms");
        builder.Property(item => item.ExpectedMeetingCount).HasColumnName("expected_meeting_count");
        builder.Property(item => item.InputRevision).HasColumnName("input_revision");
        builder.Property(item => item.UseAdvancedSolver).HasColumnName("use_advanced_solver").HasDefaultValue(true).HasSentinel(true);
        builder.Property(item => item.ProblemSnapshot).HasColumnName("problem_snapshot").HasColumnType("jsonb");
        builder.Property(item => item.BaselineScheduleVersionId).HasColumnName("baseline_schedule_version_id");
        builder.Property(item => item.RegenerationScope).HasColumnName("regeneration_scope").HasMaxLength(20).HasDefaultValue("full");
        builder.Property(item => item.ScopeTeacherId).HasColumnName("scope_teacher_id");
        builder.Property(item => item.ScopeSectionId).HasColumnName("scope_section_id");
        builder.Property(item => item.ScopeLearningGroupId).HasColumnName("scope_learning_group_id");
        builder.Property(item => item.AvailableAt).HasColumnName("available_at").HasDefaultValueSql("now()");
        builder.Property(item => item.LeasedByWorkerId).HasColumnName("leased_by_worker_id");
        builder.Property(item => item.LeaseToken).HasColumnName("lease_token");
        builder.Property(item => item.LeasedUntil).HasColumnName("leased_until");
        builder.Property(item => item.HeartbeatAt).HasColumnName("heartbeat_at");
        builder.Property(item => item.AttemptCount).HasColumnName("attempt_count").HasDefaultValue((short)0);
        builder.Property(item => item.MaxAttempts).HasColumnName("max_attempts").HasDefaultValue((short)3);
        builder.Property(item => item.CancelRequestedAt).HasColumnName("cancel_requested_at");
        builder.Property(item => item.ResultEntries).HasColumnName("result_entries").HasColumnType("jsonb");
        builder.Property(item => item.ResultMetrics).HasColumnName("result_metrics").HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb");
        builder.Property(item => item.FailureCode).HasColumnName("failure_code").HasMaxLength(64);
        builder.Property(item => item.ScheduleVersionId).HasColumnName("schedule_version_id");
        builder.Property(item => item.StartedAt).HasColumnName("started_at");
        builder.Property(item => item.CompletedAt).HasColumnName("completed_at");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.SchoolId, item.AcademicTermId, item.CreatedAt });
        builder.HasIndex(item => new { item.SchoolId, item.RequestedByUserId, item.IdempotencyKey }).IsUnique();
        builder.HasIndex(item => new { item.SchoolId, item.AcademicTermId }).IsUnique()
            .HasFilter("status IN ('queued', 'leased', 'result_ready')");
        builder.HasOne(item => item.School).WithMany().HasForeignKey(item => item.SchoolId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.AcademicTerm).WithMany().HasForeignKey(item => new { item.SchoolId, item.AcademicTermId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(item => item.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.BaselineScheduleVersion).WithMany().HasForeignKey(item => new { item.SchoolId, item.BaselineScheduleVersionId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ScheduleVersion).WithMany().HasForeignKey(item => new { item.SchoolId, item.ScheduleVersionId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Teacher>().WithMany().HasForeignKey(item => new { item.SchoolId, item.ScopeTeacherId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Section>().WithMany().HasForeignKey(item => new { item.SchoolId, item.ScopeSectionId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LearningGroup>().WithMany().HasForeignKey(item => new { item.SchoolId, item.ScopeLearningGroupId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
