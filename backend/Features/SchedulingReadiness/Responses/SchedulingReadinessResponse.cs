namespace ClassPilot.Api.Features.SchedulingReadiness.Responses;

public sealed record SchedulingReadinessResponse(
    string Code,
    string Severity,
    string EntityType,
    Guid EntityUuid,
    string Message);
