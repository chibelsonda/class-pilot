namespace ClassPilot.Api.Features.Schools.Entities;

public sealed class SchoolCalendarPolicyVersion
{
    public long Id { get; set; }

    public Guid Uuid { get; set; } = Guid.NewGuid();

    public string Code { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public DateOnly SchoolYearStartsOn { get; set; }

    public DateOnly SchoolYearEndsOn { get; set; }

    public short RequiredTermCount { get; set; }

    public short RequiredClassDays { get; set; }

    public string SourceReference { get; set; } = string.Empty;

    public string SourceUrl { get; set; } = string.Empty;

    public DateOnly ReviewedOn { get; set; }

    public DateOnly EffectiveFrom { get; set; }

    public DateTime CreatedAt { get; set; }
}
