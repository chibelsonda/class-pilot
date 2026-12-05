using ClassPilot.Api.Features.Media.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Media.Persistence;

public sealed class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        builder.ToTable("media_assets", "app", table =>
        {
            table.HasCheckConstraint(
                "ck_media_assets_kind",
                "kind IN ('school_logo', 'teacher_photo')");
            table.HasCheckConstraint(
                "ck_media_assets_size_bytes",
                "size_bytes > 0 AND size_bytes <= 2097152");
        });
        builder.HasKey(asset => asset.Id);
        builder.Property(asset => asset.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(asset => asset.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(asset => asset.SchoolId).HasColumnName("school_id");
        builder.Property(asset => asset.Kind).HasColumnName("kind").HasMaxLength(30).IsRequired();
        builder.Property(asset => asset.OwnerUuid).HasColumnName("owner_uuid").IsRequired();
        builder.Property(asset => asset.StorageKey).HasColumnName("storage_key").HasMaxLength(500).IsRequired();
        builder.Property(asset => asset.ContentType).HasColumnName("content_type").HasMaxLength(100).IsRequired();
        builder.Property(asset => asset.SizeBytes).HasColumnName("size_bytes");
        builder.Property(asset => asset.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
        builder.Property(asset => asset.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(asset => asset.DeletedAt).HasColumnName("deleted_at");
        builder.HasIndex(asset => asset.Uuid).IsUnique();
        builder.HasIndex(asset => asset.StorageKey).IsUnique();
        builder.HasIndex(asset => new { asset.SchoolId, asset.Kind, asset.OwnerUuid })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");
        builder.HasIndex(asset => asset.DeletedAt);
        builder.HasOne<ClassPilot.Api.Features.Schools.Entities.School>()
            .WithMany()
            .HasForeignKey(asset => asset.SchoolId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
