using ClassPilot.Api.Features.Teachers.Entities;

namespace ClassPilot.Api.Features.Substitutions.Entities;

public sealed class SubstitutionAssignment
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long ScheduleExceptionId { get; set; }
    public long AbsentTeacherId { get; set; }
    public long SubstituteTeacherId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ScheduleException ScheduleException { get; set; } = null!;
    public Teacher AbsentTeacher { get; set; } = null!;
    public Teacher SubstituteTeacher { get; set; } = null!;
}
