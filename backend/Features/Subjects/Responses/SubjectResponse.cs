namespace ClassPilot.Api.Features.Subjects.Responses;

public sealed record SubjectResponse(
    Guid Uuid,
    Guid SchoolUuid,
    Guid? DepartmentUuid,
    string Code,
    string Name,
    string? RequiredRoomType,
    string Color,
    bool IsActive);
