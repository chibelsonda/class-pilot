using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Subjects.Entities;
using ClassPilot.Api.Features.Subjects.Requests;
using ClassPilot.Api.Features.Subjects.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Subjects.Services;

public sealed class SubjectsService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<SubjectResponse> SaveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid? subjectUuid,
        SaveSubjectRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        long? departmentId = null;
        if (request.DepartmentUuid.HasValue)
        {
            departmentId = await dbContext.Departments
                .Where(item => item.SchoolId == schoolId && item.Uuid == request.DepartmentUuid.Value && item.IsActive)
                .Select(item => (long?)item.Id)
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new AppException("Department was not found in this school.", System.Net.HttpStatusCode.BadRequest);
        }

        var subject = subjectUuid.HasValue
            ? await dbContext.Subjects.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.Uuid == subjectUuid.Value, cancellationToken)
            : null;
        if (subjectUuid.HasValue && subject is null)
        {
            throw new AppException("Subject was not found in this school.", System.Net.HttpStatusCode.NotFound);
        }

        subject ??= new Subject { SchoolId = schoolId };
        subject.DepartmentId = departmentId;
        subject.Code = request.Code.Trim().ToUpperInvariant();
        subject.Name = request.Name.Trim();
        subject.RequiredRoomType = string.IsNullOrWhiteSpace(request.RequiredRoomType) ? null : request.RequiredRoomType.Trim();
        subject.Color = request.Color.Trim().ToUpperInvariant();
        if (subject.Id == 0) dbContext.Subjects.Add(subject);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SubjectResponse(subject.Uuid, schoolUuid, request.DepartmentUuid, subject.Code, subject.Name,
            subject.RequiredRoomType, subject.Color, subject.IsActive);
    }

    public async Task ArchiveAsync(AuthenticatedUser user, Guid schoolUuid, Guid subjectUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var subject = await dbContext.Subjects.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == subjectUuid, cancellationToken)
            ?? throw new AppException("Subject was not found in this school.", System.Net.HttpStatusCode.NotFound);
        subject.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<SubjectResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var query = dbContext.Subjects.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => EF.Functions.ILike(item.Code, $"%{term}%")
                || EF.Functions.ILike(item.Name, $"%{term}%"));
        }
        return await tenant.PageAsync(query.OrderBy(item => item.Code).ThenBy(item => item.Uuid)
            .Select(item => new SubjectResponse(item.Uuid, schoolUuid,
                item.Department == null ? null : item.Department.Uuid,
                item.Code, item.Name, item.RequiredRoomType, item.Color, item.IsActive)),
            page, pageSize, cancellationToken);
    }
}
