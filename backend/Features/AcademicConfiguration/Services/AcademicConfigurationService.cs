using System.Net;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.AcademicConfiguration.Entities;
using ClassPilot.Api.Features.AcademicConfiguration.Requests;
using ClassPilot.Api.Features.AcademicConfiguration.Responses;
using ClassPilot.Api.Features.Sections.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.AcademicConfiguration.Services;

public sealed class AcademicConfigurationService(AppDbContext dbContext, TenantDbAccess tenant)
{
    public async Task<IReadOnlyList<GradeLevelResponse>> ListGradeLevelsAsync(
        AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var grades = await dbContext.GradeLevels.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.ArchivedAt == null)
            .OrderBy(item => item.GradeNumber)
            .ToListAsync(cancellationToken);
        return grades.Select(item => ToGradeLevelResponse(item, schoolUuid)).ToArray();
    }

    public async Task<GradeLevelResponse> SaveGradeLevelAsync(
        AuthenticatedUser user, Guid schoolUuid, SaveGradeLevelRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        ValidateGradeStage(request);
        var grade = await dbContext.GradeLevels.SingleOrDefaultAsync(item => item.SchoolId == schoolId
            && (request.GradeLevelUuid.HasValue
                ? item.Uuid == request.GradeLevelUuid.Value && item.ArchivedAt == null
                : item.GradeNumber == request.GradeNumber), cancellationToken);
        if (request.GradeLevelUuid.HasValue && grade is null)
            throw new AppException("Grade level was not found in this school.", HttpStatusCode.NotFound);
        if (grade is not null && grade.GradeNumber != request.GradeNumber)
            throw new AppException("The grade number cannot be changed.");
        if (!request.GradeLevelUuid.HasValue && grade is { IsActive: true, ArchivedAt: null })
            throw new AppException("This grade level already exists. Edit its display label from the grade list.",
                HttpStatusCode.Conflict);
        grade ??= new GradeLevel { SchoolId = schoolId, GradeNumber = request.GradeNumber };
        grade.Label = request.Label.Trim();
        grade.Stage = request.Stage;
        grade.IsActive = true;
        grade.ArchivedAt = null;
        grade.UpdatedAt = DateTime.UtcNow;
        if (grade.Id == 0) dbContext.GradeLevels.Add(grade);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToGradeLevelResponse(grade, schoolUuid);
    }

    public async Task<ArchiveResponse> ArchiveGradeLevelAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid gradeLevelUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var grade = await dbContext.GradeLevels.SingleOrDefaultAsync(item => item.SchoolId == schoolId
            && item.Uuid == gradeLevelUuid && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("The grade level was not found.", HttpStatusCode.NotFound);
        grade.IsActive = false;
        grade.ArchivedAt = DateTime.UtcNow;
        grade.UpdatedAt = grade.ArchivedAt.Value;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ArchiveResponse(grade.Uuid, ToDateTimeOffset(grade.ArchivedAt.Value));
    }

    public async Task<IReadOnlyList<CurriculumResponse>> ListCurriculaAsync(
        AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken) =>
        await ListCurriculaEfAsync(user, schoolUuid, cancellationToken);

    public async Task<CurriculumResponse> SaveCurriculumAsync(
        AuthenticatedUser user, Guid schoolUuid, SaveCurriculumRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        ValidateCurriculum(request);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var curriculum = request.CurriculumUuid.HasValue
            ? await dbContext.Curricula.SingleOrDefaultAsync(item => item.SchoolId == schoolId
                && item.Uuid == request.CurriculumUuid.Value && item.ArchivedAt == null, cancellationToken)
            : null;
        if (request.CurriculumUuid.HasValue && curriculum is null)
            throw new AppException("Curriculum was not found in this school.", HttpStatusCode.NotFound);
        curriculum ??= new Curriculum { SchoolId = schoolId };
        curriculum.Name = request.Name.Trim();
        curriculum.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        curriculum.UpdatedAt = DateTime.UtcNow;
        if (curriculum.Id == 0)
        {
            dbContext.Curricula.Add(curriculum);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (request.VersionIsActive)
        {
            var activeVersions = await dbContext.CurriculumVersions
                .Where(item => item.CurriculumId == curriculum.Id && item.IsActive
                    && (!request.VersionUuid.HasValue || item.Uuid != request.VersionUuid.Value))
                .ToListAsync(cancellationToken);
            foreach (var activeVersion in activeVersions) activeVersion.IsActive = false;
        }
        var version = request.VersionUuid.HasValue
            ? await dbContext.CurriculumVersions.SingleOrDefaultAsync(item => item.SchoolId == schoolId
                && item.CurriculumId == curriculum.Id && item.Uuid == request.VersionUuid.Value,
                cancellationToken)
            : null;
        if (request.VersionUuid.HasValue && version is null)
            throw new AppException("Curriculum version was not found.", HttpStatusCode.NotFound);
        version ??= new CurriculumVersion { SchoolId = schoolId, CurriculumId = curriculum.Id };
        version.VersionLabel = request.VersionLabel.Trim();
        version.EffectiveFrom = request.EffectiveFrom;
        version.EffectiveTo = request.EffectiveTo;
        version.VerificationStatus = request.VerificationStatus;
        version.PolicyReference = string.IsNullOrWhiteSpace(request.PolicyReference) ? null : request.PolicyReference.Trim();
        version.IsActive = request.VersionIsActive;
        version.UpdatedAt = DateTime.UtcNow;
        if (version.Id == 0) dbContext.CurriculumVersions.Add(version);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetCurriculumResponseAsync(curriculum, version, schoolUuid, cancellationToken);
    }

    public async Task<ArchiveResponse> ArchiveCurriculumAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid curriculumUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var curriculum = await dbContext.Curricula.SingleOrDefaultAsync(item => item.SchoolId == schoolId
            && item.Uuid == curriculumUuid && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("The curriculum was not found.", HttpStatusCode.NotFound);
        var now = DateTime.UtcNow;
        curriculum.IsActive = false;
        curriculum.ArchivedAt = now;
        curriculum.UpdatedAt = now;
        var versions = await dbContext.CurriculumVersions
            .Where(item => item.CurriculumId == curriculum.Id && item.IsActive)
            .ToListAsync(cancellationToken);
        foreach (var version in versions) version.IsActive = false;
        var requirements = await dbContext.CurriculumRequirements
            .Where(item => item.CurriculumVersionId != 0
                && versions.Select(version => version.Id).Contains(item.CurriculumVersionId)
                && item.ArchivedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var requirement in requirements)
        {
            requirement.IsActive = false;
            requirement.ArchivedAt = now;
            requirement.UpdatedAt = now;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ArchiveResponse(curriculum.Uuid, ToDateTimeOffset(now));
    }

    public async Task<IReadOnlyList<CurriculumRequirementResponse>> ListRequirementsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid versionUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var versionExists = await dbContext.CurriculumVersions.AnyAsync(item => item.SchoolId == schoolId
            && item.Uuid == versionUuid, cancellationToken);
        if (!versionExists) throw new AppException("Curriculum version was not found.", HttpStatusCode.NotFound);
        return await dbContext.CurriculumRequirements.AsNoTracking()
            .Include(item => item.CurriculumVersion)
            .Include(item => item.Subject)
            .Include(item => item.GradeLevel)
            .Where(item => item.SchoolId == schoolId && item.CurriculumVersion.Uuid == versionUuid
                && item.ArchivedAt == null)
            .OrderBy(item => item.GradeLevel.GradeNumber).ThenBy(item => item.Subject.Code)
            .Select(item => new CurriculumRequirementResponse(
                item.Uuid, schoolUuid, item.CurriculumVersion.Uuid, item.Subject.Uuid,
                item.Subject.Code, item.Subject.Name, item.GradeLevel.Uuid,
                item.GradeLevel.GradeNumber, item.RequiredInstructionalMinutes,
                item.MeetingsPerWeek, item.MeetingDurationMinutes, item.ConsecutivePeriods,
                item.RequiredRoomType))
            .ToListAsync(cancellationToken);
    }

    public async Task<UuidMutationResponse> SaveRequirementAsync(
        AuthenticatedUser user, Guid schoolUuid, SaveCurriculumRequirementRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var version = await dbContext.CurriculumVersions.Include(item => item.Curriculum)
            .SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == request.VersionUuid
                && item.Curriculum.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Curriculum version was not found.", HttpStatusCode.NotFound);
        var subject = await dbContext.Subjects.SingleOrDefaultAsync(item => item.SchoolId == schoolId
            && item.Uuid == request.SubjectUuid && item.IsActive, cancellationToken)
            ?? throw new AppException("Subject was not found in this school.", HttpStatusCode.BadRequest);
        var grade = await dbContext.GradeLevels.SingleOrDefaultAsync(item => item.SchoolId == schoolId
            && item.Uuid == request.GradeLevelUuid && item.IsActive && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Grade level was not found in this school.", HttpStatusCode.BadRequest);
        var requirement = request.RequirementUuid.HasValue
            ? await dbContext.CurriculumRequirements.SingleOrDefaultAsync(item => item.SchoolId == schoolId
                && item.CurriculumVersionId == version.Id && item.Uuid == request.RequirementUuid.Value
                && item.ArchivedAt == null, cancellationToken)
            : null;
        if (request.RequirementUuid.HasValue && requirement is null)
            throw new AppException("Curriculum requirement was not found.", HttpStatusCode.NotFound);
        requirement ??= new CurriculumRequirement
        {
            SchoolId = schoolId,
            CurriculumVersionId = version.Id
        };
        requirement.SubjectId = subject.Id;
        requirement.GradeLevelId = grade.Id;
        requirement.RequiredInstructionalMinutes = request.RequiredInstructionalMinutes;
        requirement.MeetingsPerWeek = request.MeetingsPerWeek;
        requirement.MeetingDurationMinutes = request.MeetingDurationMinutes;
        requirement.ConsecutivePeriods = request.ConsecutivePeriods;
        requirement.RequiredRoomType = string.IsNullOrWhiteSpace(request.RequiredRoomType)
            ? null : request.RequiredRoomType.Trim();
        requirement.UpdatedAt = DateTime.UtcNow;
        if (requirement.Id == 0) dbContext.CurriculumRequirements.Add(requirement);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new UuidMutationResponse(requirement.Uuid);
    }

    public async Task<ArchiveResponse> ArchiveRequirementAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid requirementUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var requirement = await dbContext.CurriculumRequirements.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == requirementUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("The curriculum requirement was not found.", HttpStatusCode.NotFound);
        var now = DateTime.UtcNow;
        requirement.IsActive = false;
        requirement.ArchivedAt = now;
        requirement.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ArchiveResponse(requirement.Uuid, ToDateTimeOffset(now));
    }

    public async Task<IReadOnlyList<LearningGroupResponse>> ListLearningGroupsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid schoolYearUuid, Guid? academicTermUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var schoolYear = await dbContext.SchoolYears.AsNoTracking().SingleOrDefaultAsync(year =>
            year.SchoolId == schoolId && year.Uuid == schoolYearUuid && year.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("School year was not found in this school.", HttpStatusCode.BadRequest);
        long? termId = null;
        Guid? responseTermUuid = null;
        if (academicTermUuid.HasValue)
        {
            var term = await dbContext.AcademicTerms.AsNoTracking().SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.SchoolYearId == schoolYear.Id
                && item.Uuid == academicTermUuid.Value && item.ArchivedAt == null, cancellationToken)
                ?? throw new AppException("Academic term was not found in this school year.", HttpStatusCode.BadRequest);
            termId = term.Id;
            responseTermUuid = term.Uuid;
        }

        var groups = await dbContext.LearningGroups.AsNoTracking()
            .Include(group => group.AcademicTerm)
            .Where(group => group.SchoolId == schoolId && group.SchoolYearId == schoolYear.Id
                && group.ArchivedAt == null
                && (!termId.HasValue || group.AcademicTermId == termId.Value))
            .OrderBy(group => group.Name)
            .ToListAsync(cancellationToken);
        var groupIds = groups.Select(group => group.Id).ToArray();
        var sections = await (
            from membership in dbContext.LearningGroupSections.AsNoTracking()
            join section in dbContext.Sections.AsNoTracking()
                on new { membership.SchoolId, membership.SchoolYearId, SectionId = membership.SectionId }
                equals new { section.SchoolId, section.SchoolYearId, SectionId = section.Id }
            where membership.SchoolId == schoolId && groupIds.Contains(membership.LearningGroupId)
                && section.IsActive
            orderby section.GradeLevel.GradeNumber, section.Name
            select new { membership.LearningGroupId, Section = section })
            .ToListAsync(cancellationToken);

        return groups.Select(group =>
        {
            var groupSections = sections.Where(item => item.LearningGroupId == group.Id)
                .Select(item => item.Section).ToArray();
            return new LearningGroupResponse(
                group.Uuid,
                schoolUuid,
                schoolYear.Uuid,
                group.AcademicTerm?.Uuid ?? responseTermUuid,
                group.Name,
                group.Code,
                group.GroupType,
                group.IsActive,
                groupSections.Select(section => section.Uuid).ToArray(),
                groupSections.Select(section => section.Name).ToArray());
        }).ToArray();
    }

    public async Task<UuidMutationResponse> SaveLearningGroupAsync(
        AuthenticatedUser user, Guid schoolUuid, SaveLearningGroupRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var schoolYear = await dbContext.SchoolYears.SingleOrDefaultAsync(year =>
            year.SchoolId == schoolId && year.Uuid == request.SchoolYearUuid
            && year.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("School year was not found in this school.");
        long? termId = null;
        if (request.AcademicTermUuid.HasValue)
        {
            termId = await dbContext.AcademicTerms
                .Where(term => term.SchoolId == schoolId && term.SchoolYearId == schoolYear.Id
                    && term.Uuid == request.AcademicTermUuid.Value && term.ArchivedAt == null)
                .Select(term => (long?)term.Id)
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new AppException("Academic term was not found in this school year.");
        }

        var sectionUuids = request.SectionUuids.Distinct().ToArray();
        var sections = await dbContext.Sections
            .Where(section => section.SchoolId == schoolId && section.SchoolYearId == schoolYear.Id
                && section.IsActive && sectionUuids.Contains(section.Uuid))
            .ToListAsync(cancellationToken);
        if (sections.Count != sectionUuids.Length || sections.Count == 0)
        {
            throw new AppException("One or more sections were not found in this school year.");
        }

        var group = request.LearningGroupUuid.HasValue
            ? await dbContext.LearningGroups.SingleOrDefaultAsync(item =>
                item.SchoolId == schoolId && item.SchoolYearId == schoolYear.Id
                && item.Uuid == request.LearningGroupUuid.Value && item.ArchivedAt == null,
                cancellationToken)
            : null;
        if (request.LearningGroupUuid.HasValue && group is null)
        {
            throw new AppException("Learning group was not found in this school year.", HttpStatusCode.NotFound);
        }

        group ??= new LearningGroup { SchoolId = schoolId, SchoolYearId = schoolYear.Id };
        group.AcademicTermId = termId;
        group.Name = request.Name.Trim();
        group.Code = request.Code.Trim().ToUpperInvariant();
        group.GroupType = request.GroupType.Trim().ToLowerInvariant();
        group.UpdatedAt = DateTime.UtcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (group.Id == 0)
        {
            dbContext.LearningGroups.Add(group);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        await dbContext.LearningGroupSections
            .Where(item => item.SchoolId == schoolId && item.LearningGroupId == group.Id)
            .ExecuteDeleteAsync(cancellationToken);
        dbContext.LearningGroupSections.AddRange(sections.Select(section => new LearningGroupSection
        {
            SchoolId = schoolId,
            SchoolYearId = schoolYear.Id,
            LearningGroupId = group.Id,
            SectionId = section.Id,
            CreatedAt = DateTime.UtcNow
        }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new UuidMutationResponse(group.Uuid);
    }

    public async Task<ArchiveResponse> ArchiveLearningGroupAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid learningGroupUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var group = await dbContext.LearningGroups.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == learningGroupUuid && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Learning group was not found in this school.", HttpStatusCode.NotFound);
        group.IsActive = false;
        group.ArchivedAt = DateTime.UtcNow;
        group.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new ArchiveResponse(group.Uuid, new DateTimeOffset(group.ArchivedAt.Value, TimeSpan.Zero));
    }

    private async Task<IReadOnlyList<CurriculumResponse>> ListCurriculaEfAsync(
        AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var rows = await (
            from curriculum in dbContext.Curricula.AsNoTracking()
            join version in dbContext.CurriculumVersions.AsNoTracking()
                on new { curriculum.SchoolId, CurriculumId = curriculum.Id }
                equals new { version.SchoolId, CurriculumId = version.CurriculumId }
            where curriculum.SchoolId == schoolId && curriculum.ArchivedAt == null
            orderby curriculum.Name, version.CreatedAt descending
            select new
            {
                Curriculum = curriculum,
                Version = version,
                RequirementCount = dbContext.CurriculumRequirements.LongCount(requirement =>
                    requirement.CurriculumVersionId == version.Id && requirement.ArchivedAt == null)
            }).ToListAsync(cancellationToken);
        return rows.Select(row => new CurriculumResponse(
            row.Curriculum.Uuid,
            schoolUuid,
            row.Curriculum.Name,
            row.Curriculum.Description,
            row.Curriculum.IsActive,
            row.Curriculum.ArchivedAt.HasValue
                ? ToDateTimeOffset(row.Curriculum.ArchivedAt.Value) : null,
            row.Version.Uuid,
            row.Version.VersionLabel,
            row.Version.EffectiveFrom,
            row.Version.EffectiveTo,
            row.Version.VerificationStatus,
            row.Version.PolicyReference,
            row.Version.IsActive,
            row.RequirementCount)).ToArray();
    }

    private async Task<CurriculumResponse> GetCurriculumResponseAsync(
        Curriculum curriculum, CurriculumVersion version, Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var requirementCount = await dbContext.CurriculumRequirements.LongCountAsync(
            item => item.CurriculumVersionId == version.Id && item.ArchivedAt == null,
            cancellationToken);
        return new CurriculumResponse(
            curriculum.Uuid,
            schoolUuid,
            curriculum.Name,
            curriculum.Description,
            curriculum.IsActive,
            curriculum.ArchivedAt.HasValue ? ToDateTimeOffset(curriculum.ArchivedAt.Value) : null,
            version.Uuid,
            version.VersionLabel,
            version.EffectiveFrom,
            version.EffectiveTo,
            version.VerificationStatus,
            version.PolicyReference,
            version.IsActive,
            requirementCount);
    }

    private static void ValidateGradeStage(SaveGradeLevelRequest request)
    {
        var expectedStage = GradeLevel.StageFor(request.GradeNumber);
        if (!string.Equals(request.Stage, expectedStage, StringComparison.Ordinal))
            throw new AppException("The grade level stage does not match the grade number.");
    }

    private static GradeLevelResponse ToGradeLevelResponse(GradeLevel grade, Guid schoolUuid) =>
        new(
            grade.Uuid,
            schoolUuid,
            grade.GradeNumber,
            grade.Label,
            grade.Stage,
            grade.IsActive,
            grade.ArchivedAt.HasValue ? ToDateTimeOffset(grade.ArchivedAt.Value) : null);

    private static void ValidateCurriculum(SaveCurriculumRequest request)
    {
        if (request.EffectiveFrom.HasValue && request.EffectiveTo.HasValue
            && request.EffectiveFrom > request.EffectiveTo)
        {
            throw new AppException("Effective end must be on or after effective start.");
        }
    }

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value);

}
