using ClassPilot.Api.Features.Departments.Entities;

namespace ClassPilot.Api.Features.Teachers.Entities;

public sealed class Teacher
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public long? DepartmentId { get; set; }

    public Guid? AuthUserId { get; set; }

    public string? EmployeeNumber { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string? MiddleName { get; set; }

    public string LastName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string? PhotoPath { get; set; }

    public Guid? PhotoAssetUuid { get; set; }

    public int MaxDailyMinutes { get; set; } = 360;

    public int MaxWeeklyMinutes { get; set; } = 1800;

    public string? OverloadAuthorizationReference { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? ArchivedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public Department? Department { get; set; }

    public ICollection<TeacherSpecialization> Specializations { get; set; } = [];
}
