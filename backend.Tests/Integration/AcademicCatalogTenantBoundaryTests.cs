using ClassPilot.Api.Data;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Features.Departments.Services;
using ClassPilot.Api.Features.Rooms.Services;
using ClassPilot.Api.Features.Sections.Services;
using ClassPilot.Api.Features.Subjects.Services;
using ClassPilot.Api.Features.Teachers.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClassPilot.Api.Tests.Integration;

public sealed class AcademicCatalogTenantBoundaryTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Catalog_and_teacher_reads_stay_inside_the_authenticated_school()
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
        var tenant = new TenantDbAccess(dbContext);
        var departmentsService = new DepartmentsService(dbContext, tenant);
        var subjectsService = new SubjectsService(dbContext, tenant);
        var roomsService = new RoomsService(dbContext, tenant);
        var sectionsService = new SectionsService(dbContext, tenant);
        var teachersService = new TeachersService(dbContext, tenant);

        var tenantADepartments = await departmentsService.ListAsync(
            fixture.TenantAUser,
            fixture.TenantASchoolUuid,
            null,
            1,
            25,
            CancellationToken.None);
        var tenantASubjects = await subjectsService.ListAsync(
            fixture.TenantAUser,
            fixture.TenantASchoolUuid,
            null,
            1,
            25,
            CancellationToken.None);
        var tenantARooms = await roomsService.ListAsync(
            fixture.TenantAUser,
            fixture.TenantASchoolUuid,
            null,
            1,
            25,
            CancellationToken.None);
        var tenantASections = await sectionsService.ListAsync(
            fixture.TenantAUser,
            fixture.TenantASchoolUuid,
            Guid.Parse("10000000-0000-4000-8000-000000000002"),
            null,
            1,
            25,
            CancellationToken.None);
        var tenantATeachers = await teachersService.ListAsync(
            fixture.TenantAUser,
            fixture.TenantASchoolUuid,
            null,
            1,
            25,
            CancellationToken.None);

        Assert.NotEmpty(tenantADepartments.Items);
        Assert.NotEmpty(tenantASubjects.Items);
        Assert.NotEmpty(tenantARooms.Items);
        Assert.NotEmpty(tenantASections.Items);
        Assert.NotEmpty(tenantATeachers.Items);
        Assert.Equal(fixture.TenantASchoolUuid, tenantADepartments.Items[0].SchoolUuid);
        Assert.Equal(fixture.TenantASchoolUuid, tenantASubjects.Items[0].SchoolUuid);
        Assert.Equal(fixture.TenantASchoolUuid, tenantARooms.Items[0].SchoolUuid);
        Assert.Equal(fixture.TenantASchoolUuid, tenantASections.Items[0].SchoolUuid);
        Assert.Equal(fixture.TenantASchoolUuid, tenantATeachers.Items[0].SchoolUuid);
        Assert.Equal(tenantADepartments.Items.Count, tenantADepartments.Total);
        Assert.Equal(tenantASubjects.Items.Count, tenantASubjects.Total);
        Assert.Equal(tenantARooms.Items.Count, tenantARooms.Total);
        Assert.Equal(tenantASections.Items.Count, tenantASections.Total);
        Assert.Equal(tenantATeachers.Items.Count, tenantATeachers.Total);
    }
}
