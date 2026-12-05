using ClassPilot.Api.Features.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Auth.Persistence;

public sealed class AuthRefreshSessionConfiguration : IEntityTypeConfiguration<AuthRefreshSession>
{
    public void Configure(EntityTypeBuilder<AuthRefreshSession> builder)
    {
        builder.ToTable("auth_refresh_sessions", "app");
        builder.HasKey(session => session.Id);

        builder.Property(session => session.Id)
            .HasColumnName("id")
            .UseIdentityAlwaysColumn();
        builder.Property(session => session.Uuid)
            .HasColumnName("uuid")
            .HasDefaultValueSql("gen_random_uuid()")
            .IsRequired();
        builder.Property(session => session.UserId).HasColumnName("user_id");
        builder.Property(session => session.TokenHash)
            .HasColumnName("token_hash")
            .HasMaxLength(128)
            .IsRequired();
        builder.Property(session => session.ExpiresAt).HasColumnName("expires_at");
        builder.Property(session => session.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");
        builder.Property(session => session.LastUsedAt)
            .HasColumnName("last_used_at")
            .HasDefaultValueSql("now()");

        builder.HasIndex(session => session.Uuid).IsUnique();
        builder.HasIndex(session => session.TokenHash).IsUnique();
        builder.HasIndex(session => session.UserId);
        builder.HasIndex(session => session.ExpiresAt);

        builder.HasOne(session => session.User)
            .WithMany(user => user.RefreshSessions)
            .HasForeignKey(session => session.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
