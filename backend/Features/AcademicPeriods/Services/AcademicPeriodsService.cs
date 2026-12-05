using System.Net;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.AcademicPeriods.Requests;
using ClassPilot.Api.Features.AcademicPeriods.Responses;
using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.AcademicPeriods.Services;

public sealed class AcademicPeriodsService(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<SchoolYearResponse>> ListSchoolYearsAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await GetAuthorizedSchoolIdAsync(user, schoolUuid, cancellationToken);

        return await dbContext.SchoolYears
            .AsNoTracking()
            .Where(year => year.SchoolId == schoolId && year.ArchivedAt == null)
            .OrderByDescending(year => year.StartsOn)
            .ThenBy(year => year.Uuid)
            .Select(year => new SchoolYearResponse(
                year.Uuid,
                schoolUuid,
                year.Name,
                year.StartsOn,
                year.EndsOn,
                year.IsActive,
                year.ArchivedAt.HasValue ? new DateTimeOffset(year.ArchivedAt.Value) : null))
            .ToListAsync(cancellationToken);
    }

    public async Task<SchoolYearResponse> SaveSchoolYearAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid? schoolYearUuid,
        SaveSchoolYearRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await GetAuthorizedSchoolIdAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var schoolYear = schoolYearUuid.HasValue
            ? await dbContext.SchoolYears.SingleOrDefaultAsync(
                year => year.SchoolId == schoolId
                    && year.Uuid == schoolYearUuid.Value
                    && year.ArchivedAt == null,
                cancellationToken)
            : null;

        if (schoolYearUuid.HasValue && schoolYear is null)
        {
            throw NotFound("School year was not found in this school.");
        }

        if (request.IsActive)
        {
            await dbContext.SchoolYears
                .Where(year => year.SchoolId == schoolId
                    && year.IsActive
                    && (!schoolYearUuid.HasValue || year.Uuid != schoolYearUuid.Value))
                .ExecuteUpdateAsync(update => update.SetProperty(year => year.IsActive, false), cancellationToken);
        }

        schoolYear ??= new SchoolYear { SchoolId = schoolId };
        schoolYear.Name = request.Name.Trim();
        schoolYear.StartsOn = request.StartsOn;
        schoolYear.EndsOn = request.EndsOn;
        schoolYear.IsActive = request.IsActive;

        if (schoolYear.Id == 0)
        {
            dbContext.SchoolYears.Add(schoolYear);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToResponse(schoolYear, schoolUuid);
    }

    public async Task ArchiveSchoolYearAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid schoolYearUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await GetAuthorizedSchoolIdAsync(user, schoolUuid, cancellationToken);
        var schoolYear = await dbContext.SchoolYears.SingleOrDefaultAsync(
            year => year.SchoolId == schoolId && year.Uuid == schoolYearUuid && year.ArchivedAt == null,
            cancellationToken)
            ?? throw NotFound("School year was not found in this school.");

        if (schoolYear.IsActive)
        {
            throw InvalidRequest("Only an inactive school year can be archived.");
        }

        var archivedAt = DateTime.UtcNow;
        schoolYear.IsActive = false;
        schoolYear.ArchivedAt = archivedAt;
        await dbContext.AcademicTerms
            .Where(term => term.SchoolId == schoolId && term.SchoolYearId == schoolYear.Id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(term => term.IsActive, false)
                .SetProperty(term => term.ArchivedAt, term => term.ArchivedAt ?? archivedAt), cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AcademicTermResponse>> ListAcademicTermsAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid schoolYearUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await GetAuthorizedSchoolIdAsync(user, schoolUuid, cancellationToken);
        var schoolYearId = await GetSchoolYearIdAsync(schoolId, schoolYearUuid, cancellationToken);

        return await dbContext.AcademicTerms
            .AsNoTracking()
            .Where(term => term.SchoolId == schoolId
                && term.SchoolYearId == schoolYearId
                && term.ArchivedAt == null)
            .OrderBy(term => term.Sequence)
            .ThenBy(term => term.StartsOn)
            .ThenBy(term => term.Uuid)
            .Select(ToResponseExpression(schoolUuid, schoolYearUuid))
            .ToListAsync(cancellationToken);
    }

    public async Task<AcademicTermResponse> SaveAcademicTermAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid? academicTermUuid,
        SaveAcademicTermRequest request,
        CancellationToken cancellationToken)
    {
        var schoolId = await GetAuthorizedSchoolIdAsync(user, schoolUuid, cancellationToken);
        var schoolYear = await dbContext.SchoolYears.SingleOrDefaultAsync(
            year => year.SchoolId == schoolId
                && year.Uuid == request.SchoolYearUuid
                && year.ArchivedAt == null,
            cancellationToken)
            ?? throw NotFound("School year was not found in this school.");

        if (request.StartsOn < schoolYear.StartsOn || request.EndsOn > schoolYear.EndsOn)
        {
            throw InvalidRequest("Academic term dates must fall inside the school year.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = academicTermUuid.HasValue
            ? await dbContext.AcademicTerms.SingleOrDefaultAsync(
                candidate => candidate.SchoolId == schoolId
                    && candidate.SchoolYearId == schoolYear.Id
                    && candidate.Uuid == academicTermUuid.Value
                    && candidate.ArchivedAt == null,
                cancellationToken)
            : null;

        if (academicTermUuid.HasValue && term is null)
        {
            throw NotFound("Academic term was not found in this school year.");
        }

        if (request.IsActive)
        {
            await dbContext.AcademicTerms
                .Where(candidate => candidate.SchoolYearId == schoolYear.Id
                    && candidate.IsActive
                    && (!academicTermUuid.HasValue || candidate.Uuid != academicTermUuid.Value))
                .ExecuteUpdateAsync(update => update.SetProperty(candidate => candidate.IsActive, false), cancellationToken);
        }

        term ??= new AcademicTerm { SchoolId = schoolId, SchoolYearId = schoolYear.Id };
        term.Name = request.Name.Trim();
        term.Sequence = request.Sequence;
        term.StartsOn = request.StartsOn;
        term.EndsOn = request.EndsOn;
        term.IsActive = request.IsActive;

        if (term.Id == 0)
        {
            dbContext.AcademicTerms.Add(term);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToResponse(term, schoolUuid, request.SchoolYearUuid);
    }

    public async Task ArchiveAcademicTermAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid academicTermUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await GetAuthorizedSchoolIdAsync(user, schoolUuid, cancellationToken);
        var term = await dbContext.AcademicTerms.SingleOrDefaultAsync(
            candidate => candidate.SchoolId == schoolId
                && candidate.Uuid == academicTermUuid
                && candidate.ArchivedAt == null,
            cancellationToken)
            ?? throw NotFound("Academic term was not found in this school.");

        if (term.IsActive)
        {
            throw InvalidRequest("Only an inactive academic term can be archived.");
        }

        term.IsActive = false;
        term.ArchivedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<DepedCalendarSetupResponse> ApplyDepedCalendarSetupAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid schoolYearUuid,
        ApplyDepedCalendarSetupRequest request,
        CancellationToken cancellationToken)
    {
        var school = await GetAuthorizedSchoolAsync(user, schoolUuid, cancellationToken);
        if (school.SchoolType is not ("public_secondary" or "public_integrated" or "science_high_school"))
        {
            throw InvalidRequest("The reviewed DepEd calendar setup applies only to covered public schools.");
        }

        var schoolYear = await dbContext.SchoolYears.SingleOrDefaultAsync(
            year => year.SchoolId == school.Id
                && year.Uuid == schoolYearUuid
                && year.ArchivedAt == null,
            cancellationToken)
            ?? throw NotFound("School year was not found in this school.");

        var policy = await dbContext.SchoolCalendarPolicyVersions
            .AsNoTracking()
            .Where(candidate => candidate.SchoolYearStartsOn <= schoolYear.EndsOn
                && candidate.SchoolYearEndsOn >= schoolYear.StartsOn)
            .OrderByDescending(candidate => candidate.EffectiveFrom)
            .ThenByDescending(candidate => candidate.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw InvalidRequest("No reviewed DepEd calendar policy covers this school year.");

        if (policy.RequiredTermCount != 3)
        {
            throw InvalidRequest("The selected calendar policy is not supported by this three-term setup action.");
        }

        if (request.Term1EndsOn < policy.SchoolYearStartsOn
            || request.Term2EndsOn <= request.Term1EndsOn
            || request.Term2EndsOn >= policy.SchoolYearEndsOn)
        {
            throw InvalidRequest("Term boundaries must be ordered inside the reviewed school-year dates.");
        }

        var extraTerms = await dbContext.AcademicTerms.AnyAsync(term =>
            term.SchoolId == school.Id
                && term.SchoolYearId == schoolYear.Id
                && term.ArchivedAt == null
                && (term.Sequence < 1 || term.Sequence > 3), cancellationToken);
        if (extraTerms)
        {
            throw InvalidRequest("Archive academic terms outside sequences 1 through 3 before applying the DepEd calendar.");
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        schoolYear.StartsOn = policy.SchoolYearStartsOn;
        schoolYear.EndsOn = policy.SchoolYearEndsOn;

        await UpsertDepedTermAsync(school, schoolYear, 1, "Term 1", policy.SchoolYearStartsOn,
            request.Term1EndsOn, cancellationToken);
        await UpsertDepedTermAsync(school, schoolYear, 2, "Term 2", request.Term1EndsOn.AddDays(1),
            request.Term2EndsOn, cancellationToken);
        await UpsertDepedTermAsync(school, schoolYear, 3, "Term 3", request.Term2EndsOn.AddDays(1),
            policy.SchoolYearEndsOn, cancellationToken);

        var activeTermExists = await dbContext.AcademicTerms.AnyAsync(term =>
            term.SchoolYearId == schoolYear.Id && term.ArchivedAt == null && term.IsActive, cancellationToken);
        if (!activeTermExists)
        {
            var firstTerm = await dbContext.AcademicTerms.SingleAsync(term =>
                term.SchoolYearId == schoolYear.Id && term.Sequence == 1, cancellationToken);
            firstTerm.IsActive = true;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var count = await dbContext.AcademicTerms.CountAsync(term =>
            term.SchoolYearId == schoolYear.Id && term.ArchivedAt == null, cancellationToken);
        return new DepedCalendarSetupResponse(
            schoolYearUuid,
            schoolYear.StartsOn,
            schoolYear.EndsOn,
            count);
    }

    private async Task UpsertDepedTermAsync(
        School school,
        SchoolYear schoolYear,
        short sequence,
        string name,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken cancellationToken)
    {
        var term = await dbContext.AcademicTerms.SingleOrDefaultAsync(candidate =>
            candidate.SchoolId == school.Id
                && candidate.SchoolYearId == schoolYear.Id
                && candidate.Sequence == sequence, cancellationToken);
        term ??= new AcademicTerm
        {
            SchoolId = school.Id,
            SchoolYearId = schoolYear.Id,
            Sequence = sequence
        };
        term.Name = name;
        term.StartsOn = startsOn;
        term.EndsOn = endsOn;
        term.ArchivedAt = null;
        if (term.Id == 0)
        {
            dbContext.AcademicTerms.Add(term);
        }
    }

    private async Task<School> GetAuthorizedSchoolAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken) =>
        await dbContext.SchoolMemberships
            .Where(membership => membership.User.Uuid == user.UserId
                && membership.Status == "active"
                && membership.School.Uuid == schoolUuid
                && membership.School.Status == "active")
            .Select(membership => membership.School)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new AppException(
            "You are not authorized to access this school.", HttpStatusCode.Forbidden);

    private async Task<long> GetAuthorizedSchoolIdAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        CancellationToken cancellationToken) =>
        (await GetAuthorizedSchoolAsync(user, schoolUuid, cancellationToken)).Id;

    private async Task<long> GetSchoolYearIdAsync(
        long schoolId,
        Guid schoolYearUuid,
        CancellationToken cancellationToken) =>
        await dbContext.SchoolYears
            .Where(year => year.SchoolId == schoolId && year.Uuid == schoolYearUuid)
            .Select(year => (long?)year.Id)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw NotFound("School year was not found in this school.");

    private static SchoolYearResponse ToResponse(SchoolYear year, Guid schoolUuid) => new(
        year.Uuid,
        schoolUuid,
        year.Name,
        year.StartsOn,
        year.EndsOn,
        year.IsActive,
        year.ArchivedAt.HasValue ? new DateTimeOffset(year.ArchivedAt.Value) : null);

    private static AcademicTermResponse ToResponse(AcademicTerm term, Guid schoolUuid, Guid schoolYearUuid) => new(
        term.Uuid,
        schoolUuid,
        schoolYearUuid,
        term.Name,
        term.Sequence,
        term.StartsOn,
        term.EndsOn,
        term.IsActive,
        term.ArchivedAt.HasValue ? new DateTimeOffset(term.ArchivedAt.Value) : null);

    private static System.Linq.Expressions.Expression<Func<AcademicTerm, AcademicTermResponse>> ToResponseExpression(
        Guid schoolUuid,
        Guid schoolYearUuid) => candidate => new AcademicTermResponse(
            candidate.Uuid,
            schoolUuid,
            schoolYearUuid,
            candidate.Name,
            candidate.Sequence,
            candidate.StartsOn,
            candidate.EndsOn,
            candidate.IsActive,
            candidate.ArchivedAt.HasValue ? new DateTimeOffset(candidate.ArchivedAt.Value) : null);

    private static AppException NotFound(string message) => new(message, HttpStatusCode.NotFound);

    private static AppException InvalidRequest(string message) => new(message, HttpStatusCode.BadRequest);
}
