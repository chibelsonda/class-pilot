using System.Net;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Dashboard.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Dashboard.Services;

public sealed class DashboardService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<DashboardSummaryResponse> GetSummaryAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var summary = await dbContext.Schools.AsNoTracking()
            .Where(school => school.Id == schoolId)
            .Select(school => new DashboardSummaryResponse(
                school.Uuid,
                dbContext.Teachers.LongCount(teacher => teacher.SchoolId == school.Id),
                dbContext.Departments.LongCount(department => department.SchoolId == school.Id),
                dbContext.Subjects.LongCount(subject => subject.SchoolId == school.Id),
                dbContext.Sections.LongCount(section => section.SchoolId == school.Id),
                dbContext.Rooms.LongCount(room => room.SchoolId == school.Id),
                dbContext.TeachingAssignments.LongCount(assignment => assignment.SchoolId == school.Id),
                dbContext.ScheduleVersions.LongCount(version => version.SchoolId == school.Id),
                dbContext.ScheduleVersions.LongCount(version =>
                    version.SchoolId == school.Id && version.Status == "published")))
            .SingleOrDefaultAsync(cancellationToken);

        return summary ?? throw new AppException(
            "The school was not found.", HttpStatusCode.NotFound);
    }
}
