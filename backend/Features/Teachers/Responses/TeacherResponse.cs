namespace ClassPilot.Api.Features.Teachers.Responses;

public sealed record TeacherResponse(
    Guid Uuid,
    Guid SchoolUuid,
    Guid? DepartmentUuid,
    string? EmployeeNumber,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Email,
    Guid? PhotoAssetUuid,
    bool IsActive);
