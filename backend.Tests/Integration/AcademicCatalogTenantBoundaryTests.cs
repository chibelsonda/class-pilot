using System.Data.Common;
using ClassPilot.Api.Data;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Features.Departments.Services;
using ClassPilot.Api.Features.Rooms.Services;
using ClassPilot.Api.Features.Sections.Services;
using ClassPilot.Api.Features.Subjects.Services;
using ClassPilot.Api.Features.Teachers.Requests;
using ClassPilot.Api.Features.Teachers.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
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

    [RequiresSchoolsTenantFixtureFact]
    public async Task Teacher_count_and_page_share_a_snapshot_during_a_concurrent_insert()
    {
        var fixture = TenantFixture.Load();
        var employeeNumber = $"TEST-{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.ConnectionString);
        await using var writer = new AppDbContext(options.Options);
        var writerService = new TeachersService(writer, new TenantDbAccess(writer));
        Guid? createdTeacher = null;
        var interceptor = new AfterCountInterceptor(async cancellationToken =>
        {
            var teacher = await writerService.CreateAsync(
                fixture.TenantAUser, fixture.TenantASchoolUuid,
                new SaveTeacherRequest(null, employeeNumber, "Test", null, "Teacher", null),
                cancellationToken);
            createdTeacher = teacher.Uuid;
        });
        await using var reader = new AppDbContext(options.AddInterceptors(interceptor).Options);
        var readerService = new TeachersService(reader, new TenantDbAccess(reader));

        try
        {
            var page = await readerService.ListAsync(
                fixture.TenantAUser, fixture.TenantASchoolUuid, employeeNumber, 1, 25, CancellationToken.None);
            Assert.NotNull(createdTeacher);
            Assert.Equal(0, page.Total);
            Assert.Empty(page.Items);

            var refreshed = await readerService.ListAsync(
                fixture.TenantAUser, fixture.TenantASchoolUuid, employeeNumber, 1, 25, CancellationToken.None);
            Assert.Equal(1, refreshed.Total);
            Assert.Equal(createdTeacher, Assert.Single(refreshed.Items).Uuid);
        }
        finally
        {
            if (createdTeacher is Guid teacherUuid)
            {
                await writerService.ArchiveAsync(
                    fixture.TenantAUser, fixture.TenantASchoolUuid, teacherUuid, CancellationToken.None);
            }
        }
    }

    private sealed class AfterCountInterceptor(Func<CancellationToken, Task> afterCount) : DbCommandInterceptor
    {
        private bool hasRun;

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command, CommandExecutedEventData eventData, DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            if (!hasRun && command.CommandText.Contains("count(*)", StringComparison.OrdinalIgnoreCase))
            {
                hasRun = true;
                await afterCount(cancellationToken);
            }

            return result;
        }
    }
}
