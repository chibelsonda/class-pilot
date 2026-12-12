namespace ClassPilot.Api.Features.Schedules.Entities;

public sealed class ScheduleVersion
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long AcademicTermId { get; set; }
    public int VersionNumber { get; set; }
    public string Status { get; set; } = "draft";
    public int Revision { get; set; } = 1;
    public long? InputRevision { get; set; }
    public int? Seed { get; set; }
    public string GenerationMetadata { get; set; } = "{}";
    public Guid CreatedBy { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public ICollection<ScheduleEntry> Entries { get; set; } = [];
}
