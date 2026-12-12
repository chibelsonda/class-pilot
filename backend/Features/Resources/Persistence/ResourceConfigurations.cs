using ClassPilot.Api.Features.Departments.Entities;
using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Subjects.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClassPilot.Api.Features.Resources.Persistence;

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("departments", "app");
        builder.HasKey(department => department.Id);
        builder.Property(department => department.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(department => department.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(department => department.SchoolId).HasColumnName("school_id");
        builder.Property(department => department.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(department => department.Code).HasColumnName("code").HasMaxLength(40);
        builder.Property(department => department.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(department => department.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(department => department.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(department => department.Uuid).IsUnique();
        builder.HasIndex(department => new { department.SchoolId, department.Name }).IsUnique();
        builder.HasAlternateKey(department => new { department.SchoolId, department.Id });
    }
}

public sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.ToTable("subjects", "app");
        builder.HasKey(subject => subject.Id);
        builder.Property(subject => subject.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(subject => subject.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(subject => subject.SchoolId).HasColumnName("school_id");
        builder.Property(subject => subject.DepartmentId).HasColumnName("department_id");
        builder.Property(subject => subject.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
        builder.Property(subject => subject.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(subject => subject.RequiredRoomType).HasColumnName("required_room_type").HasMaxLength(100);
        builder.Property(subject => subject.Color).HasColumnName("color").HasMaxLength(7).HasDefaultValue("#047857");
        builder.Property(subject => subject.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(subject => subject.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(subject => subject.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(subject => subject.Uuid).IsUnique();
        builder.HasIndex(subject => new { subject.SchoolId, subject.Code }).IsUnique();
        builder.HasAlternateKey(subject => new { subject.SchoolId, subject.Id });
        builder.HasOne(subject => subject.Department).WithMany()
            .HasForeignKey(subject => new { subject.SchoolId, subject.DepartmentId })
            .HasPrincipalKey(department => new { department.SchoolId, department.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("rooms", "app");
        builder.HasKey(room => room.Id);
        builder.Property(room => room.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(room => room.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(room => room.SchoolId).HasColumnName("school_id");
        builder.Property(room => room.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
        builder.Property(room => room.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(room => room.RoomType).HasColumnName("room_type").HasMaxLength(100).IsRequired();
        builder.Property(room => room.Capacity).HasColumnName("capacity");
        builder.Property(room => room.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(room => room.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(room => room.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(room => room.Uuid).IsUnique();
        builder.HasIndex(room => new { room.SchoolId, room.Code }).IsUnique();
        builder.HasAlternateKey(room => new { room.SchoolId, room.Id });
    }
}

public sealed class SectionConfiguration : IEntityTypeConfiguration<Section>
{
    public void Configure(EntityTypeBuilder<Section> builder)
    {
        builder.ToTable("sections", "app");
        builder.HasKey(section => section.Id);
        builder.Property(section => section.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(section => section.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(section => section.SchoolId).HasColumnName("school_id");
        builder.Property(section => section.SchoolYearId).HasColumnName("school_year_id");
        builder.Property(section => section.Code).HasColumnName("code").HasMaxLength(40).IsRequired();
        builder.Property(section => section.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.Property(section => section.GradeLevelId).HasColumnName("grade_level_id");
        builder.Property(section => section.StudentCount).HasColumnName("student_count");
        builder.Property(section => section.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(section => section.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(section => section.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(section => section.Uuid).IsUnique();
        builder.HasIndex(section => new { section.SchoolYearId, section.GradeLevelId, section.Name }).IsUnique();
        builder.HasAlternateKey(section => new { section.SchoolId, section.SchoolYearId, section.Id });
        builder.HasOne(section => section.SchoolYear).WithMany()
            .HasForeignKey(section => new { section.SchoolId, section.SchoolYearId })
            .HasPrincipalKey(year => new { year.SchoolId, year.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(section => section.GradeLevel).WithMany()
            .HasForeignKey(section => new { section.SchoolId, section.GradeLevelId })
            .HasPrincipalKey(grade => new { grade.SchoolId, grade.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.ToTable("teachers", "app");
        builder.HasKey(teacher => teacher.Id);
        builder.Property(teacher => teacher.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(teacher => teacher.Uuid).HasColumnName("uuid").HasDefaultValueSql("gen_random_uuid()");
        builder.Property(teacher => teacher.SchoolId).HasColumnName("school_id");
        builder.Property(teacher => teacher.DepartmentId).HasColumnName("department_id");
        builder.Property(teacher => teacher.AuthUserId).HasColumnName("auth_user_id");
        builder.Property(teacher => teacher.EmployeeNumber).HasColumnName("employee_number").HasMaxLength(50);
        builder.Property(teacher => teacher.FirstName).HasColumnName("first_name").HasMaxLength(100).IsRequired();
        builder.Property(teacher => teacher.MiddleName).HasColumnName("middle_name").HasMaxLength(100);
        builder.Property(teacher => teacher.LastName).HasColumnName("last_name").HasMaxLength(100).IsRequired();
        builder.Property(teacher => teacher.Email).HasColumnName("email").HasMaxLength(320);
        builder.Property(teacher => teacher.PhotoPath).HasColumnName("photo_path");
        builder.Property(teacher => teacher.PhotoAssetUuid).HasColumnName("photo_asset_uuid");
        builder.Property(teacher => teacher.MaxDailyMinutes).HasColumnName("max_daily_minutes").HasDefaultValue(360);
        builder.Property(teacher => teacher.MaxWeeklyMinutes).HasColumnName("max_weekly_minutes").HasDefaultValue(1800);
        builder.Property(teacher => teacher.OverloadAuthorizationReference)
            .HasColumnName("overload_authorization_reference").HasMaxLength(250);
        builder.Property(teacher => teacher.IsActive).HasColumnName("is_active").HasDefaultValue(true);
        builder.Property(teacher => teacher.ArchivedAt).HasColumnName("archived_at");
        builder.Property(teacher => teacher.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("now()");
        builder.Property(teacher => teacher.UpdatedAt).HasColumnName("updated_at").HasDefaultValueSql("now()");
        builder.HasIndex(teacher => teacher.Uuid).IsUnique();
        builder.HasIndex(teacher => new { teacher.SchoolId, teacher.AuthUserId }).IsUnique().HasFilter("auth_user_id is not null and archived_at is null");
        builder.HasIndex(teacher => new { teacher.SchoolId, teacher.EmployeeNumber }).IsUnique();
        builder.HasAlternateKey(teacher => new { teacher.SchoolId, teacher.Id });
        builder.HasOne(teacher => teacher.Department).WithMany()
            .HasForeignKey(teacher => new { teacher.SchoolId, teacher.DepartmentId })
            .HasPrincipalKey(department => new { department.SchoolId, department.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class TeacherSpecializationConfiguration : IEntityTypeConfiguration<TeacherSpecialization>
{
    public void Configure(EntityTypeBuilder<TeacherSpecialization> builder)
    {
        builder.ToTable("teacher_specializations", "app");
        builder.HasKey(specialization => new
        {
            specialization.TeacherId,
            specialization.SubjectId
        });
        builder.Property(specialization => specialization.SchoolId).HasColumnName("school_id");
        builder.Property(specialization => specialization.TeacherId).HasColumnName("teacher_id");
        builder.Property(specialization => specialization.SubjectId).HasColumnName("subject_id");
        builder.HasOne(specialization => specialization.Teacher).WithMany(teacher => teacher.Specializations)
            .HasForeignKey(specialization => new { specialization.SchoolId, specialization.TeacherId })
            .HasPrincipalKey(teacher => new { teacher.SchoolId, teacher.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(specialization => specialization.Subject)
            .WithMany()
            .HasForeignKey(specialization => new { specialization.SchoolId, specialization.SubjectId })
            .HasPrincipalKey(subject => new { subject.SchoolId, subject.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
