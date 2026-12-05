using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schools.Services;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Tests.Integration;

public sealed class SchoolsTenantBoundaryTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Each_authenticated_user_receives_only_their_tenant_school_contexts()
    {
        var fixture = TenantFixture.Load();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.ConnectionString)
            .Options;
        await using var dbContext = new AppDbContext(options);
        var schoolsService = new SchoolsService(dbContext);

        Assert.NotEqual(fixture.TenantASchoolUuid, fixture.TenantBSchoolUuid);

        var tenantASchools = await schoolsService.ListMySchoolsAsync(
            fixture.TenantAUser,
            CancellationToken.None);
        var tenantBSchools = await schoolsService.ListMySchoolsAsync(
            fixture.TenantBUser,
            CancellationToken.None);

        Assert.NotEmpty(tenantASchools);
        Assert.NotEmpty(tenantBSchools);
        Assert.All(tenantASchools, school => Assert.Equal(fixture.TenantASchoolUuid, school.SchoolUuid));
        Assert.All(tenantBSchools, school => Assert.Equal(fixture.TenantBSchoolUuid, school.SchoolUuid));
        Assert.DoesNotContain(tenantASchools, school => school.SchoolUuid == fixture.TenantBSchoolUuid);
        Assert.DoesNotContain(tenantBSchools, school => school.SchoolUuid == fixture.TenantASchoolUuid);
    }
}
