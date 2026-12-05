using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Platform.Entities;
using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Platform.Persistence;

public sealed class PlatformAdministratorConfiguration : IEntityTypeConfiguration<PlatformAdministrator>
{
    public void Configure(EntityTypeBuilder<PlatformAdministrator> builder)
    {
        builder.ToTable("platform_administrators", "app", table =>
        {
            table.HasCheckConstraint("ck_platform_administrators_status", "status IN ('active', 'suspended')");
        });
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.UserId).HasColumnName("user_id");
        builder.Property(item => item.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("active");
        builder.Property(item => item.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => item.UserId).IsUnique();
        builder.HasOne(item => item.User).WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(item => item.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
    }
}

public sealed class PlatformAuditLogConfiguration : IEntityTypeConfiguration<PlatformAuditLog>
{
    public void Configure(EntityTypeBuilder<PlatformAuditLog> builder)
    {
        builder.ToTable("platform_audit_logs", "app");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.Action).HasColumnName("action").HasMaxLength(120).IsRequired();
        builder.Property(item => item.ResourceType).HasColumnName("resource_type").HasMaxLength(80).IsRequired();
        builder.Property(item => item.ResourceUuid).HasColumnName("resource_uuid");
        builder.Property(item => item.ChangeSummary).HasColumnName("change_summary").HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb");
        builder.Property(item => item.CorrelationUuid).HasColumnName("correlation_uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.CreatedAt, item.Uuid });
        builder.HasIndex(item => new { item.SchoolId, item.CreatedAt });
        builder.HasOne<User>().WithMany().HasForeignKey(item => item.ActorUserId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(item => item.School).WithMany().HasForeignKey(item => item.SchoolId).OnDelete(DeleteBehavior.SetNull);
    }
}
