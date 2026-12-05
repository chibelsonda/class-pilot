using ClassPilot.Api.Features.Subjects.Entities;

namespace ClassPilot.Api.Features.AcademicConfiguration.Entities;

public sealed class CurriculumRequirement
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long CurriculumVersionId { get; set; }
    public long SubjectId { get; set; }
    public long GradeLevelId { get; set; }
    public int RequiredInstructionalMinutes { get; set; }
    public short MeetingsPerWeek { get; set; }
    public int MeetingDurationMinutes { get; set; }
    public short ConsecutivePeriods { get; set; } = 1;
    public string? RequiredRoomType { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public CurriculumVersion CurriculumVersion { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public GradeLevel GradeLevel { get; set; } = null!;
}
