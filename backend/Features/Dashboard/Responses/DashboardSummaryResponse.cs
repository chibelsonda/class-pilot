namespace ClassPilot.Api.Features.Dashboard.Responses;

public sealed record DashboardSummaryResponse(
    Guid SchoolUuid,
    long TeacherCount,
    long DepartmentCount,
    long SubjectCount,
    long SectionCount,
    long RoomCount,
    long AssignmentCount,
    long ScheduleVersionCount,
    long PublishedScheduleCount);
