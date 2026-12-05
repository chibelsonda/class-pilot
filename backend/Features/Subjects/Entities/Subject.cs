using ClassPilot.Api.Features.Departments.Entities;

namespace ClassPilot.Api.Features.Subjects.Entities;

public sealed class Subject
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public long SchoolId { get; set; }

    public long? DepartmentId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? RequiredRoomType { get; set; }

    public string Color { get; set; } = "#047857";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public Department? Department { get; set; }
}
