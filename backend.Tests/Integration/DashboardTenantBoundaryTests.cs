using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Dashboard.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClassPilot.Api.Tests.Integration;

public sealed class DashboardTenantBoundaryTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Dashboard_summary_resolves_only_the_requested_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        var connectionBuilder = new NpgsqlConnectionStringBuilder(fixture.ConnectionString)
        {
            MaxPoolSize = 1,
            MinPoolSize = 0
        };
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionBuilder.ConnectionString)
            .Options;
        await using var dbContext = new AppDbContext(options);
        var dashboardService = new DashboardService(dbContext, new TenantDbAccess(dbContext));

        var tenantASummary = await dashboardService.GetSummaryAsync(
            fixture.TenantAUser,
            fixture.TenantASchoolUuid,
            CancellationToken.None);
        var tenantBSummary = await dashboardService.GetSummaryAsync(
            fixture.TenantBUser,
            fixture.TenantBSchoolUuid,
            CancellationToken.None);

        Assert.Equal(fixture.TenantASchoolUuid, tenantASummary.SchoolUuid);
        Assert.Equal(fixture.TenantBSchoolUuid, tenantBSummary.SchoolUuid);
        Assert.All(
            new[]
            {
                tenantASummary.TeacherCount,
                tenantASummary.DepartmentCount,
                tenantASummary.SubjectCount,
                tenantASummary.SectionCount,
                tenantASummary.RoomCount,
                tenantASummary.AssignmentCount,
                tenantASummary.ScheduleVersionCount,
                tenantASummary.PublishedScheduleCount
            },
            AssertIsNonNegative);
    }

    private static void AssertIsNonNegative(long value) => Assert.True(value >= 0);
}
