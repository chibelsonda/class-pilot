using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.Schools.Entities;

namespace ClassPilot.Api.Features.SchedulingJobs.Entities;

public sealed class ScheduleGenerationJob
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long AcademicTermId { get; set; }
    public long RequestedByUserId { get; set; }
    public Guid IdempotencyKey { get; set; }
    public string Status { get; set; } = "queued";
    public string SolverKind { get; set; } = "ortools_cp_sat";
    public int Seed { get; set; }
    public int TimeLimitMs { get; set; }
    public int ExpectedMeetingCount { get; set; }
    public long? InputRevision { get; set; }
    public bool UseAdvancedSolver { get; set; } = true;
    public string ProblemSnapshot { get; set; } = "{}";
    public long? BaselineScheduleVersionId { get; set; }
    public string RegenerationScope { get; set; } = "full";
    public long? ScopeTeacherId { get; set; }
    public long? ScopeSectionId { get; set; }
    public long? ScopeLearningGroupId { get; set; }
    public DateTime AvailableAt { get; set; }
    public long? LeasedByWorkerId { get; set; }
    public Guid? LeaseToken { get; set; }
    public DateTime? LeasedUntil { get; set; }
    public DateTime? HeartbeatAt { get; set; }
    public short AttemptCount { get; set; }
    public short MaxAttempts { get; set; } = 3;
    public DateTime? CancelRequestedAt { get; set; }
    public string? ResultEntries { get; set; }
    public string ResultMetrics { get; set; } = "{}";
    public string? FailureCode { get; set; }
    public long? ScheduleVersionId { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public School School { get; set; } = null!;
    public AcademicTerm AcademicTerm { get; set; } = null!;
    public ScheduleVersion? BaselineScheduleVersion { get; set; }
    public ScheduleVersion? ScheduleVersion { get; set; }
}
