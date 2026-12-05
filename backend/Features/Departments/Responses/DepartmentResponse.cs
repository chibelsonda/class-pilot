namespace ClassPilot.Api.Features.Departments.Responses;

public sealed record DepartmentResponse(
    Guid Uuid,
    Guid SchoolUuid,
    string Name,
    string? Code,
    bool IsActive);
