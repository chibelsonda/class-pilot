using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Subjects.Entities;
using ClassPilot.Api.Features.Teachers.Entities;

namespace ClassPilot.Api.Features.SchedulingInputs.Entities;

public sealed class TeachingAssignment
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long SchoolYearId { get; set; }
    public long AcademicTermId { get; set; }
    public long TeacherId { get; set; }
    public long SubjectId { get; set; }
    public long? SectionId { get; set; }
    public long? LearningGroupId { get; set; }
    public short MeetingsPerWeek { get; set; }
    public int MeetingDurationMinutes { get; set; }
    public int? RequiredInstructionalMinutes { get; set; }
    public short ConsecutivePeriods { get; set; } = 1;
    public string? RequiredRoomType { get; set; }
    public long? PreferredRoomId { get; set; }
    public bool IsLocked { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public Subject Subject { get; set; } = null!;
    public Section? Section { get; set; }
    public LearningGroup? LearningGroup { get; set; }
    public Room? PreferredRoom { get; set; }
}
