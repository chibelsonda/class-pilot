using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Teachers.Entities;
using ClassPilot.Api.Features.Teachers.Requests;
using ClassPilot.Api.Features.Teachers.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Teachers.Services;

public sealed class TeachersService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<IReadOnlyList<TeacherSpecializationOptionResponse>> ListSpecializationOptionsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid teacherUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var teacherExists = await dbContext.Teachers.AnyAsync(teacher =>
            teacher.SchoolId == schoolId && teacher.Uuid == teacherUuid && teacher.IsActive, cancellationToken);
        if (!teacherExists)
        {
            throw new AppException("Teacher was not found in this school.", System.Net.HttpStatusCode.NotFound);
        }

        return await dbContext.Subjects.AsNoTracking()
            .Where(subject => subject.SchoolId == schoolId && subject.IsActive)
            .OrderBy(subject => subject.Code)
            .ThenBy(subject => subject.Uuid)
            .Select(subject => new TeacherSpecializationOptionResponse(
                subject.Uuid,
                subject.Code,
                subject.Name,
                subject.Department == null ? null : subject.Department.Name,
                dbContext.TeacherSpecializations.Any(specialization =>
                    specialization.SchoolId == schoolId
                    && specialization.Teacher.Uuid == teacherUuid
                    && specialization.SubjectId == subject.Id)))
            .ToListAsync(cancellationToken);
    }

    public async Task<TeacherSpecializationsSavedResponse> SaveSpecializationsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid teacherUuid,
        SaveTeacherSpecializationsRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var teacher = await dbContext.Teachers.SingleOrDefaultAsync(candidate =>
            candidate.SchoolId == schoolId && candidate.Uuid == teacherUuid && candidate.IsActive,
            cancellationToken)
            ?? throw new AppException("Teacher was not found in this school.", System.Net.HttpStatusCode.NotFound);
        var subjectIds = await dbContext.Subjects
            .Where(subject => subject.SchoolId == schoolId
                && subject.IsActive
                && request.SubjectUuids.Contains(subject.Uuid))
            .Select(subject => subject.Id)
            .ToListAsync(cancellationToken);
        if (subjectIds.Count != request.SubjectUuids.Distinct().Count())
        {
            throw new AppException("One or more subjects were not found in this school.", System.Net.HttpStatusCode.BadRequest);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.TeacherSpecializations
            .Where(specialization => specialization.SchoolId == schoolId && specialization.TeacherId == teacher.Id)
            .ExecuteDeleteAsync(cancellationToken);
        dbContext.TeacherSpecializations.AddRange(subjectIds.Select(subjectId => new TeacherSpecialization
        {
            SchoolId = schoolId,
            TeacherId = teacher.Id,
            SubjectId = subjectId
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new TeacherSpecializationsSavedResponse(teacherUuid, subjectIds.Count);
    }

    public Task<TeacherResponse> CreateAsync(
        AuthenticatedUser user, Guid schoolUuid, SaveTeacherRequest request, CancellationToken cancellationToken) =>
        SaveAsync(user, schoolUuid, null, request, cancellationToken);

    public Task<TeacherResponse> UpdateAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid teacherUuid,
        SaveTeacherRequest request, CancellationToken cancellationToken) =>
        SaveAsync(user, schoolUuid, teacherUuid, request, cancellationToken);

    public async Task ArchiveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid teacherUuid, CancellationToken cancellationToken)
    {
        var (schoolId, _) = await tenant.RequireMembershipAsync(
            user, schoolUuid, ["school_administrator"], cancellationToken);
        var teacher = await dbContext.Teachers.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == teacherUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Teacher was not found in this school.", System.Net.HttpStatusCode.NotFound);
        teacher.IsActive = false;
        teacher.ArchivedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<TeacherResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var query = dbContext.Teachers.AsNoTracking()
            .Where(teacher => teacher.SchoolId == schoolId && teacher.IsActive && teacher.ArchivedAt == null);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(teacher => EF.Functions.ILike(teacher.FirstName, $"%{term}%")
                || EF.Functions.ILike(teacher.LastName, $"%{term}%")
                || (teacher.EmployeeNumber != null && EF.Functions.ILike(teacher.EmployeeNumber, $"%{term}%")));
        }
        return await tenant.PageAsync(query.OrderBy(teacher => teacher.LastName)
            .ThenBy(teacher => teacher.FirstName).ThenBy(teacher => teacher.Uuid)
            .Select(teacher => new TeacherResponse(
                teacher.Uuid,
                schoolUuid,
                teacher.Department == null ? null : teacher.Department.Uuid,
                teacher.EmployeeNumber,
                teacher.FirstName,
                teacher.MiddleName,
                teacher.LastName,
                teacher.Email,
                teacher.PhotoAssetUuid,
                teacher.IsActive)), page, pageSize, cancellationToken);
    }

    private async Task<TeacherResponse> SaveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid? teacherUuid,
        SaveTeacherRequest request, CancellationToken cancellationToken)
    {
        var (schoolId, _) = await tenant.RequireMembershipAsync(
            user, schoolUuid, ["school_administrator"], cancellationToken);
        long? departmentId = null;
        if (request.DepartmentUuid.HasValue)
        {
            departmentId = await dbContext.Departments
                .Where(department => department.SchoolId == schoolId
                    && department.Uuid == request.DepartmentUuid.Value && department.IsActive)
                .Select(department => (long?)department.Id)
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new AppException("Department was not found in this school.", System.Net.HttpStatusCode.BadRequest);
        }

        var teacher = teacherUuid.HasValue
            ? await dbContext.Teachers.SingleOrDefaultAsync(candidate =>
                candidate.SchoolId == schoolId && candidate.Uuid == teacherUuid.Value
                && candidate.ArchivedAt == null, cancellationToken)
            : null;
        if (teacherUuid.HasValue && teacher is null)
        {
            throw new AppException("Teacher was not found in this school.", System.Net.HttpStatusCode.NotFound);
        }

        teacher ??= new Teacher { SchoolId = schoolId };
        teacher.DepartmentId = departmentId;
        teacher.EmployeeNumber = string.IsNullOrWhiteSpace(request.EmployeeNumber) ? null : request.EmployeeNumber.Trim();
        teacher.FirstName = request.FirstName.Trim();
        teacher.MiddleName = string.IsNullOrWhiteSpace(request.MiddleName) ? null : request.MiddleName.Trim();
        teacher.LastName = request.LastName.Trim();
        teacher.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim().ToLowerInvariant();
        if (teacher.Id == 0) dbContext.Teachers.Add(teacher);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new TeacherResponse(teacher.Uuid, schoolUuid, request.DepartmentUuid, teacher.EmployeeNumber,
            teacher.FirstName, teacher.MiddleName, teacher.LastName, teacher.Email, teacher.PhotoAssetUuid, teacher.IsActive);
    }
}
