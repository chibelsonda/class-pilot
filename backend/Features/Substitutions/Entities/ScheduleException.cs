using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.Schedules.Entities;

namespace ClassPilot.Api.Features.Substitutions.Entities;

public sealed class ScheduleException
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long ScheduleEntryId { get; set; }
    public long? TeacherAbsenceId { get; set; }
    public DateOnly OccurrenceDate { get; set; }
    public string ExceptionType { get; set; } = string.Empty;
    public long? ReplacementRoomId { get; set; }
    public string Status { get; set; } = "pending";
    public string Reason { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ScheduleEntry ScheduleEntry { get; set; } = null!;
    public TeacherAbsence? TeacherAbsence { get; set; }
    public Room? ReplacementRoom { get; set; }
    public ICollection<SubstitutionAssignment> SubstitutionAssignments { get; set; } = [];
}
