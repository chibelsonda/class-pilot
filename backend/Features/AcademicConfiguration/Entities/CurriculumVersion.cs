namespace ClassPilot.Api.Features.AcademicConfiguration.Entities;

public sealed class CurriculumVersion
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long SchoolId { get; set; }
    public long CurriculumId { get; set; }
    public string VersionLabel { get; set; } = string.Empty;
    public DateOnly? EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string VerificationStatus { get; set; } = "unverified";
    public string? PolicyReference { get; set; }
    public string? ReviewDecision { get; set; }
    public long? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewNotes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Curriculum Curriculum { get; set; } = null!;
    public ICollection<CurriculumRequirement> Requirements { get; set; } = [];
}
