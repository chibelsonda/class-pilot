namespace ClassPilot.Api.Features.Platform.Entities;

using ClassPilot.Api.Features.Schools.Entities;

public sealed class PlatformAuditLog
{
    public long Id { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public long? ActorUserId { get; set; }
    public long? SchoolId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public Guid? ResourceUuid { get; set; }
    public string ChangeSummary { get; set; } = "{}";
    public Guid CorrelationUuid { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; }
    public School? School { get; set; }
}
