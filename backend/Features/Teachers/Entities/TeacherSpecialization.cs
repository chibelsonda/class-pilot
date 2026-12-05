using ClassPilot.Api.Features.Subjects.Entities;

namespace ClassPilot.Api.Features.Teachers.Entities;

public sealed class TeacherSpecialization
{
    public long SchoolId { get; set; }

    public long TeacherId { get; set; }

    public long SubjectId { get; set; }

    public Teacher Teacher { get; set; } = null!;

    public Subject Subject { get; set; } = null!;
}
