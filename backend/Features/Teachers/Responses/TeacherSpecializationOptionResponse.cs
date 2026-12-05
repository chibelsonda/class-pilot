namespace ClassPilot.Api.Features.Teachers.Responses;

public sealed record TeacherSpecializationOptionResponse(
    Guid SubjectUuid,
    string SubjectCode,
    string SubjectName,
    string? DepartmentName,
    bool IsSelected);

public sealed record TeacherSpecializationsSavedResponse(
    Guid TeacherUuid,
    long SubjectCount);
