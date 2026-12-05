using ClassPilot.Api.Features.Schedules.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Schedules.Persistence;

public sealed class ScheduleEditOperationConfiguration : IEntityTypeConfiguration<ScheduleEditOperation>
{
    public void Configure(EntityTypeBuilder<ScheduleEditOperation> builder)
    {
        builder.ToTable("schedule_edit_operations", "app");
        builder.HasKey(operation => operation.Id);
        builder.Property(operation => operation.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(operation => operation.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(operation => operation.SchoolId).HasColumnName("school_id");
        builder.Property(operation => operation.ScheduleVersionId).HasColumnName("schedule_version_id");
        builder.Property(operation => operation.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(operation => operation.OperationType).HasColumnName("operation_type").HasMaxLength(20).IsRequired();
        builder.Property(operation => operation.BeforeState).HasColumnName("before_state").HasColumnType("jsonb").IsRequired();
        builder.Property(operation => operation.AfterState).HasColumnName("after_state").HasColumnType("jsonb").IsRequired();
        builder.Property(operation => operation.IsApplied).HasColumnName("is_applied").HasDefaultValue(true);
        builder.Property(operation => operation.UndoneAt).HasColumnName("undone_at");
        builder.Property(operation => operation.RedoneAt).HasColumnName("redone_at");
        builder.Property(operation => operation.SupersededAt).HasColumnName("superseded_at");
        builder.Property(operation => operation.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(operation => operation.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(operation => operation.Uuid).IsUnique();
        builder.HasAlternateKey(operation => new { operation.SchoolId, operation.Id });
        builder.HasIndex(operation => new { operation.ScheduleVersionId, operation.Id });
        builder.HasOne<ScheduleVersion>()
            .WithMany()
            .HasForeignKey(operation => new { operation.SchoolId, operation.ScheduleVersionId })
            .HasPrincipalKey(version => new { version.SchoolId, version.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ScheduleChangeEventConfiguration : IEntityTypeConfiguration<ScheduleChangeEvent>
{
    public void Configure(EntityTypeBuilder<ScheduleChangeEvent> builder)
    {
        builder.ToTable("schedule_change_events", "app");
        builder.HasKey(change => change.Id);
        builder.Property(change => change.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(change => change.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(change => change.SchoolId).HasColumnName("school_id");
        builder.Property(change => change.ScheduleVersionId).HasColumnName("schedule_version_id");
        builder.Property(change => change.ScheduleVersionUuid).HasColumnName("schedule_version_uuid");
        builder.Property(change => change.Revision).HasColumnName("revision");
        builder.Property(change => change.Status).HasColumnName("status").HasMaxLength(30).IsRequired();
        builder.Property(change => change.EventType).HasColumnName("event_type").HasMaxLength(30).IsRequired();
        builder.Property(change => change.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasIndex(change => change.Uuid).IsUnique();
        builder.HasAlternateKey(change => new { change.SchoolId, change.Id });
        builder.HasIndex(change => new { change.ScheduleVersionUuid, change.Id });
        builder.HasOne<ScheduleVersion>()
            .WithMany()
            .HasForeignKey(change => new { change.SchoolId, change.ScheduleVersionId })
            .HasPrincipalKey(version => new { version.SchoolId, version.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
