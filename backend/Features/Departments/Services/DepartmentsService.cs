using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Departments.Entities;
using ClassPilot.Api.Features.Departments.Requests;
using ClassPilot.Api.Features.Departments.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Departments.Services;

public sealed class DepartmentsService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<DepartmentResponse> SaveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid? departmentUuid,
        SaveDepartmentRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var department = departmentUuid.HasValue
            ? await dbContext.Departments.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.Uuid == departmentUuid.Value, cancellationToken)
            : null;
        if (departmentUuid.HasValue && department is null)
        {
            throw new AppException("Department was not found in this school.", System.Net.HttpStatusCode.NotFound);
        }

        department ??= new Department { SchoolId = schoolId };
        department.Name = request.Name.Trim();
        department.Code = string.IsNullOrWhiteSpace(request.Code) ? null : request.Code.Trim().ToUpperInvariant();
        if (department.Id == 0) dbContext.Departments.Add(department);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new DepartmentResponse(department.Uuid, schoolUuid, department.Name, department.Code, department.IsActive);
    }

    public async Task ArchiveAsync(AuthenticatedUser user, Guid schoolUuid, Guid departmentUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var department = await dbContext.Departments.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == departmentUuid, cancellationToken)
            ?? throw new AppException("Department was not found in this school.", System.Net.HttpStatusCode.NotFound);
        department.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<DepartmentResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var query = dbContext.Departments.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => EF.Functions.ILike(item.Name, $"%{term}%")
                || (item.Code != null && EF.Functions.ILike(item.Code, $"%{term}%")));
        }
        return await tenant.PageAsync(query.OrderBy(item => item.Name).ThenBy(item => item.Uuid)
            .Select(item => new DepartmentResponse(item.Uuid, schoolUuid, item.Name, item.Code, item.IsActive)),
            page, pageSize, cancellationToken);
    }
}
