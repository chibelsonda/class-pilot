using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Schools.Persistence;

public sealed class SchoolConfiguration : IEntityTypeConfiguration<School>
{
    public void Configure(EntityTypeBuilder<School> builder)
    {
        builder.ToTable("schools", "app", table =>
        {
            table.HasCheckConstraint(
                "ck_schools_school_type",
                "school_type IN ('public_secondary', 'public_integrated', 'science_high_school', 'private', 'laboratory', 'other')");
            table.HasCheckConstraint(
                "ck_schools_supported_grade_levels",
                "cardinality(supported_grade_levels) > 0 AND supported_grade_levels <@ ARRAY[7,8,9,10,11,12]::smallint[]");
        });
        builder.HasKey(school => school.Id);
        builder.Property(school => school.Id).UseIdentityAlwaysColumn().HasColumnName("id");
        builder.Property(school => school.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(school => school.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(school => school.SchoolCode).HasColumnName("school_code").HasMaxLength(50);
        builder.Property(school => school.SchoolType).HasColumnName("school_type").HasMaxLength(40).HasDefaultValue("public_secondary");
        builder.Property(school => school.Region).HasColumnName("region").HasMaxLength(120);
        builder.Property(school => school.SchoolsDivision).HasColumnName("schools_division").HasMaxLength(160);
        builder.Property(school => school.District).HasColumnName("district").HasMaxLength(160);
        builder.Property(school => school.Address).HasColumnName("address").HasMaxLength(500);
        builder.Property(school => school.SchoolHeadName).HasColumnName("school_head_name").HasMaxLength(200);
        builder.Property(school => school.ContactEmail).HasColumnName("contact_email").HasMaxLength(320);
        builder.Property(school => school.ContactPhone).HasColumnName("contact_phone").HasMaxLength(50);
        builder.Property(school => school.LogoPath).HasColumnName("logo_path").HasMaxLength(300);
        builder.Property(school => school.LogoAssetUuid).HasColumnName("logo_asset_uuid");
        builder.Property(school => school.SupportedGradeLevels)
            .HasColumnName("supported_grade_levels")
            .HasColumnType("smallint[]")
            .HasDefaultValueSql("ARRAY[7,8,9,10,11,12]::smallint[]");
        builder.Property(school => school.Timezone).HasColumnName("timezone").HasMaxLength(100).HasDefaultValue("Asia/Manila");
        builder.Property(school => school.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("active");
        builder.Property(school => school.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(school => school.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(school => school.Uuid).IsUnique();
    }
}

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles", "app");
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Id).UseIdentityAlwaysColumn().HasColumnName("id");
        builder.Property(role => role.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(role => role.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
        builder.Property(role => role.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(role => role.IsPlatformRole).HasColumnName("is_platform_role");
        builder.HasIndex(role => role.Uuid).IsUnique();
        builder.HasIndex(role => role.Code).IsUnique();
    }
}

public sealed class SchoolMembershipConfiguration : IEntityTypeConfiguration<SchoolMembership>
{
    public void Configure(EntityTypeBuilder<SchoolMembership> builder)
    {
        builder.ToTable("school_memberships", "app");
        builder.HasKey(membership => membership.Id);
        builder.Property(membership => membership.Id).UseIdentityAlwaysColumn().HasColumnName("id");
        builder.Property(membership => membership.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(membership => membership.SchoolId).HasColumnName("school_id");
        builder.Property(membership => membership.UserId).HasColumnName("user_id");
        builder.Property(membership => membership.Status).HasColumnName("status").HasMaxLength(30).HasDefaultValue("invited");
        builder.Property(membership => membership.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(membership => membership.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(membership => membership.Uuid).IsUnique();
        builder.HasIndex(membership => new { membership.SchoolId, membership.UserId }).IsUnique();
        builder.HasOne(membership => membership.School).WithMany(school => school.Memberships).HasForeignKey(membership => membership.SchoolId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(membership => membership.User).WithMany().HasForeignKey(membership => membership.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MembershipRoleConfiguration : IEntityTypeConfiguration<MembershipRole>
{
    public void Configure(EntityTypeBuilder<MembershipRole> builder)
    {
        builder.ToTable("membership_roles", "app");
        builder.HasKey(role => new { role.MembershipId, role.RoleId });
        builder.Property(role => role.MembershipId).HasColumnName("membership_id");
        builder.Property(role => role.RoleId).HasColumnName("role_id");
        builder.HasOne(role => role.Membership).WithMany(membership => membership.MembershipRoles).HasForeignKey(role => role.MembershipId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(role => role.Role).WithMany(role => role.MembershipRoles).HasForeignKey(role => role.RoleId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SchoolYearConfiguration : IEntityTypeConfiguration<SchoolYear>
{
    public void Configure(EntityTypeBuilder<SchoolYear> builder)
    {
        builder.ToTable("school_years", "app");
        builder.HasKey(year => year.Id);
        builder.Property(year => year.Id).UseIdentityAlwaysColumn().HasColumnName("id");
        builder.Property(year => year.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(year => year.SchoolId).HasColumnName("school_id");
        builder.Property(year => year.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.Property(year => year.StartsOn).HasColumnName("starts_on");
        builder.Property(year => year.EndsOn).HasColumnName("ends_on");
        builder.Property(year => year.IsActive).HasColumnName("is_active");
        builder.Property(year => year.ArchivedAt).HasColumnName("archived_at");
        builder.Property(year => year.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(year => year.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(year => year.Uuid).IsUnique();
        builder.HasIndex(year => new { year.SchoolId, year.Name }).IsUnique();
        builder.HasAlternateKey(year => new { year.SchoolId, year.Id });
        builder.HasIndex(year => year.SchoolId)
            .IsUnique()
            .HasFilter("is_active = true");
        builder.HasOne(year => year.School).WithMany(school => school.SchoolYears).HasForeignKey(year => year.SchoolId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AcademicTermConfiguration : IEntityTypeConfiguration<AcademicTerm>
{
    public void Configure(EntityTypeBuilder<AcademicTerm> builder)
    {
        builder.ToTable("academic_terms", "app");
        builder.HasKey(term => term.Id);
        builder.Property(term => term.Id).UseIdentityAlwaysColumn().HasColumnName("id");
        builder.Property(term => term.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(term => term.SchedulingInputRevision).HasColumnName("scheduling_input_revision");
        builder.Property(term => term.SchoolId).HasColumnName("school_id");
        builder.Property(term => term.SchoolYearId).HasColumnName("school_year_id");
        builder.Property(term => term.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
        builder.Property(term => term.Sequence).HasColumnName("sequence");
        builder.Property(term => term.StartsOn).HasColumnName("starts_on");
        builder.Property(term => term.EndsOn).HasColumnName("ends_on");
        builder.Property(term => term.IsActive).HasColumnName("is_active");
        builder.Property(term => term.ArchivedAt).HasColumnName("archived_at");
        builder.Property(term => term.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(term => term.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(term => term.Uuid).IsUnique();
        builder.HasAlternateKey(term => new { term.SchoolId, term.Id });
        builder.HasIndex(term => new { term.SchoolYearId, term.Sequence }).IsUnique();
        builder.HasAlternateKey(term => new { term.SchoolId, term.SchoolYearId, term.Id });
        builder.HasOne(term => term.School).WithMany().HasForeignKey(term => term.SchoolId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(term => term.SchoolYear).WithMany(year => year.AcademicTerms).HasForeignKey(term => term.SchoolYearId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class SchoolCalendarPolicyVersionConfiguration : IEntityTypeConfiguration<SchoolCalendarPolicyVersion>
{
    public void Configure(EntityTypeBuilder<SchoolCalendarPolicyVersion> builder)
    {
        builder.ToTable("school_calendar_policy_versions", "app");
        builder.HasKey(policy => policy.Id);
        builder.Property(policy => policy.Id).UseIdentityAlwaysColumn().HasColumnName("id");
        builder.Property(policy => policy.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(policy => policy.Code).HasColumnName("code").HasMaxLength(100).IsRequired();
        builder.Property(policy => policy.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(policy => policy.SchoolYearStartsOn).HasColumnName("school_year_starts_on");
        builder.Property(policy => policy.SchoolYearEndsOn).HasColumnName("school_year_ends_on");
        builder.Property(policy => policy.RequiredTermCount).HasColumnName("required_term_count");
        builder.Property(policy => policy.RequiredClassDays).HasColumnName("required_class_days");
        builder.Property(policy => policy.SourceReference).HasColumnName("source_reference").HasMaxLength(500).IsRequired();
        builder.Property(policy => policy.SourceUrl).HasColumnName("source_url").HasMaxLength(500).IsRequired();
        builder.Property(policy => policy.ReviewedOn).HasColumnName("reviewed_on");
        builder.Property(policy => policy.EffectiveFrom).HasColumnName("effective_from");
        builder.Property(policy => policy.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.HasIndex(policy => policy.Uuid).IsUnique();
        builder.HasIndex(policy => policy.Code).IsUnique();
    }
}
