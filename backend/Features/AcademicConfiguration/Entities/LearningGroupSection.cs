namespace ClassPilot.Api.Features.AcademicConfiguration.Entities;

public sealed class LearningGroupSection
{
    public long SchoolId { get; set; }
    public long SchoolYearId { get; set; }
    public long LearningGroupId { get; set; }
    public long SectionId { get; set; }
    public DateTime CreatedAt { get; set; }
}
