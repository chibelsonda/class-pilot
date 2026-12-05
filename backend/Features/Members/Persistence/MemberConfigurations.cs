using ClassPilot.Api.Features.Members.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Members.Persistence;

public sealed class SchoolInvitationConfiguration : IEntityTypeConfiguration<SchoolInvitation>
{
    public void Configure(EntityTypeBuilder<SchoolInvitation> builder)
    {
        builder.ToTable("school_invitations", "app", table =>
        {
            table.HasCheckConstraint(
                "ck_school_invitations_delivery_attempts",
                "delivery_attempts BETWEEN 0 AND 5");
        });
        builder.HasKey(invitation => invitation.Id);
        builder.Property(invitation => invitation.Id)
            .HasColumnName("id")
            .UseIdentityAlwaysColumn();
        builder.Property(invitation => invitation.Uuid)
            .HasColumnName("uuid")
            .HasDefaultValueSql("gen_random_uuid()");
        builder.Property(invitation => invitation.SchoolId).HasColumnName("school_id");
        builder.Property(invitation => invitation.Email)
            .HasColumnName("email")
            .HasMaxLength(320)
            .IsRequired();
        builder.Property(invitation => invitation.RoleId).HasColumnName("role_id");
        builder.Property(invitation => invitation.TokenHash)
            .HasColumnName("token_hash")
            .HasColumnType("bytea")
            .IsRequired();
        builder.Property(invitation => invitation.Status)
            .HasColumnName("status")
            .HasMaxLength(30)
            .HasDefaultValue("pending");
        builder.Property(invitation => invitation.ExpiresAt).HasColumnName("expires_at");
        builder.Property(invitation => invitation.InvitedByUserId).HasColumnName("invited_by");
        builder.Property(invitation => invitation.AcceptedByUserId).HasColumnName("accepted_by");
        builder.Property(invitation => invitation.AcceptedAt).HasColumnName("accepted_at");
        builder.Property(invitation => invitation.DeliveryStatus)
            .HasColumnName("delivery_status")
            .HasMaxLength(30)
            .HasDefaultValue("pending");
        builder.Property(invitation => invitation.DeliveryAttempts)
            .HasColumnName("delivery_attempts")
            .HasDefaultValue(0);
        builder.Property(invitation => invitation.LastDeliveryAt).HasColumnName("last_delivery_at");
        builder.Property(invitation => invitation.DeliveredAt).HasColumnName("delivered_at");
        builder.Property(invitation => invitation.LastDeliveryError)
            .HasColumnName("last_delivery_error")
            .HasMaxLength(200);
        builder.Property(invitation => invitation.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");
        builder.Property(invitation => invitation.UpdatedAt)
            .HasColumnName("updated_at")
            .HasDefaultValueSql("now()");

        builder.HasIndex(invitation => invitation.Uuid).IsUnique();
        builder.HasIndex(invitation => invitation.TokenHash).IsUnique();
        builder.HasIndex(invitation => new { invitation.SchoolId, invitation.Email })
            .IsUnique()
            .HasFilter("status = 'pending'");

        builder.HasOne(invitation => invitation.School)
            .WithMany()
            .HasForeignKey(invitation => invitation.SchoolId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(invitation => invitation.Role)
            .WithMany()
            .HasForeignKey(invitation => invitation.RoleId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(invitation => invitation.InvitedByUser)
            .WithMany()
            .HasForeignKey(invitation => invitation.InvitedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(invitation => invitation.AcceptedByUser)
            .WithMany()
            .HasForeignKey(invitation => invitation.AcceptedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
