using ClassPilot.Api.Features.Schools.Entities;

namespace ClassPilot.Api.Features.Imports.Entities;

public sealed class ImportJob
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long? SchoolYearId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Status { get; set; } = "processing";
    public int RowCount { get; set; }
    public int ImportedCount { get; set; }
    public int ErrorCount { get; set; }
    public long CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public School School { get; set; } = null!;
    public SchoolYear? SchoolYear { get; set; }
    public ICollection<ImportError> Errors { get; set; } = [];
}
