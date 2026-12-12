using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Sections.Requests;
using ClassPilot.Api.Features.Sections.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Sections.Services;

public sealed class SectionsService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<SectionResponse> SaveAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid? sectionUuid,
        SaveSectionRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var schoolYear = await dbContext.SchoolYears.SingleOrDefaultAsync(year =>
            year.SchoolId == schoolId && year.Uuid == request.SchoolYearUuid && year.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("School year was not found in this school.", System.Net.HttpStatusCode.BadRequest);
        var section = sectionUuid.HasValue
            ? await dbContext.Sections.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.Uuid == sectionUuid.Value, cancellationToken)
            : null;
        if (sectionUuid.HasValue && section is null)
        {
            throw new AppException("Section was not found in this school.", System.Net.HttpStatusCode.NotFound);
        }

        var grade = await dbContext.GradeLevels.AsNoTracking().SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == request.GradeLevelUuid, cancellationToken)
            ?? throw new AppException("Select a grade level from this school.");
        var keepsExistingGrade = section is not null
            && section.GradeLevelId == grade.Id && section.SchoolYearId == schoolYear.Id;
        if (!keepsExistingGrade && (!grade.IsActive || grade.ArchivedAt.HasValue))
            throw new AppException("Select an active grade level for this section.");

        section ??= new Section { SchoolId = schoolId };
        section.SchoolYearId = schoolYear.Id;
        section.Code = request.Code.Trim().ToUpperInvariant();
        section.Name = request.Name.Trim();
        section.GradeLevelId = grade.Id;
        section.StudentCount = request.StudentCount;
        if (section.Id == 0) dbContext.Sections.Add(section);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new SectionResponse(section.Uuid, schoolUuid, request.SchoolYearUuid, section.Code,
            section.Name, grade.Uuid, grade.GradeNumber, section.StudentCount, section.IsActive);
    }

    public async Task ArchiveAsync(AuthenticatedUser user, Guid schoolUuid, Guid sectionUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var section = await dbContext.Sections.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == sectionUuid, cancellationToken)
            ?? throw new AppException("Section was not found in this school.", System.Net.HttpStatusCode.NotFound);
        section.IsActive = false;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResponse<SectionResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid schoolYearUuid, string? search,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var schoolYearId = await dbContext.SchoolYears
            .Where(year => year.SchoolId == schoolId && year.Uuid == schoolYearUuid)
            .Select(year => (long?)year.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("School year was not found in this school.", System.Net.HttpStatusCode.BadRequest);
        var query = dbContext.Sections.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.SchoolYearId == schoolYearId && item.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => EF.Functions.ILike(item.Code, $"%{term}%")
                || EF.Functions.ILike(item.Name, $"%{term}%"));
        }
        return await tenant.PageAsync(query.OrderBy(item => item.GradeLevel.GradeNumber).ThenBy(item => item.Name).ThenBy(item => item.Uuid)
            .Select(item => new SectionResponse(item.Uuid, schoolUuid, schoolYearUuid, item.Code,
                item.Name, item.GradeLevel.Uuid, item.GradeLevel.GradeNumber, item.StudentCount, item.IsActive)),
            page, pageSize, cancellationToken);
    }
}
