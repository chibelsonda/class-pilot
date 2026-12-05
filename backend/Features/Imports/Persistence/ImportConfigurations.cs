using ClassPilot.Api.Features.Auth.Entities;
using ClassPilot.Api.Features.Imports.Entities;
using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Imports.Persistence;

public sealed class ImportJobConfiguration : IEntityTypeConfiguration<ImportJob>
{
    public void Configure(EntityTypeBuilder<ImportJob> builder)
    {
        builder.ToTable("import_jobs", "app", table =>
        {
            table.HasCheckConstraint("ck_import_jobs_resource_type", "resource_type IN ('departments', 'subjects', 'sections', 'rooms', 'teachers')");
            table.HasCheckConstraint("ck_import_jobs_status", "status IN ('processing', 'completed', 'failed')");
            table.HasCheckConstraint("ck_import_jobs_counts", "row_count >= 0 AND imported_count >= 0 AND error_count >= 0");
        });
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(item => item.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.SchoolYearId).HasColumnName("school_year_id");
        builder.Property(item => item.ResourceType).HasColumnName("resource_type").HasMaxLength(30).IsRequired();
        builder.Property(item => item.FileName).HasColumnName("file_name").HasMaxLength(250).IsRequired();
        builder.Property(item => item.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
        builder.Property(item => item.RowCount).HasColumnName("row_count");
        builder.Property(item => item.ImportedCount).HasColumnName("imported_count");
        builder.Property(item => item.ErrorCount).HasColumnName("error_count");
        builder.Property(item => item.CreatedByUserId).HasColumnName("created_by_user_id");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(item => item.CompletedAt).HasColumnName("completed_at");
        builder.HasIndex(item => item.Uuid).IsUnique();
        builder.HasIndex(item => new { item.SchoolId, item.CreatedAt });
        builder.HasAlternateKey(item => new { item.SchoolId, item.Id });
        builder.HasOne(item => item.School).WithMany().HasForeignKey(item => item.SchoolId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.SchoolYear).WithMany().HasForeignKey(item => new { item.SchoolId, item.SchoolYearId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(item => item.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ImportErrorConfiguration : IEntityTypeConfiguration<ImportError>
{
    public void Configure(EntityTypeBuilder<ImportError> builder)
    {
        builder.ToTable("import_errors", "app", table =>
        {
            table.HasCheckConstraint("ck_import_errors_row_number", "row_number > 1");
        });
        builder.HasKey(item => new { item.ImportJobId, item.RowNumber, item.Message });
        builder.Property(item => item.ImportJobId).HasColumnName("import_job_id");
        builder.Property(item => item.SchoolId).HasColumnName("school_id");
        builder.Property(item => item.RowNumber).HasColumnName("row_number");
        builder.Property(item => item.FieldName).HasColumnName("field_name");
        builder.Property(item => item.Message).HasColumnName("message").IsRequired();
        builder.Property(item => item.RowData).HasColumnName("row_data").HasColumnType("jsonb").HasDefaultValueSql("'{}'::jsonb");
        builder.Property(item => item.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasOne(item => item.ImportJob).WithMany(item => item.Errors)
            .HasForeignKey(item => item.ImportJobId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ImportJob>().WithMany().HasForeignKey(item => new { item.SchoolId, item.ImportJobId })
            .HasPrincipalKey(item => new { item.SchoolId, item.Id }).OnDelete(DeleteBehavior.Cascade);
    }
}
