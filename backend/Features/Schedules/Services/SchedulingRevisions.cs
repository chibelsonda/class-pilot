using System.Net;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Schedules.Services;

public sealed class SchedulingRevisions(AppDbContext dbContext)
{
    public async Task<AcademicTerm> LockTermAsync(
        long schoolId, Guid termUuid, CancellationToken cancellationToken) =>
        (await dbContext.AcademicTerms.FromSqlInterpolated($"""
            SELECT * FROM app.academic_terms
            WHERE school_id = {schoolId} AND uuid = {termUuid} AND archived_at IS NULL
            FOR UPDATE
            """).AsNoTracking().ToListAsync(cancellationToken)).SingleOrDefault()
            ?? throw new AppException("Academic term was not found in this school.", HttpStatusCode.NotFound);

    public async Task<AcademicTerm> LockVersionTermAsync(
        long schoolId, Guid versionUuid, CancellationToken cancellationToken) =>
        (await dbContext.AcademicTerms.FromSqlInterpolated($"""
            SELECT term.* FROM app.academic_terms term
            JOIN app.schedule_versions version
              ON version.school_id = term.school_id AND version.academic_term_id = term.id
            WHERE term.school_id = {schoolId} AND version.uuid = {versionUuid} AND term.archived_at IS NULL
            FOR UPDATE OF term
            """).AsNoTracking().ToListAsync(cancellationToken)).SingleOrDefault()
            ?? throw new AppException("Schedule version or academic term was not found in this school.", HttpStatusCode.NotFound);

    internal static void RequireCurrent(AcademicTerm term, long? inputRevision)
    {
        if (inputRevision != term.SchedulingInputRevision)
            throw new AppException(inputRevision is null
                    ? "This schedule predates input tracking. Generate a current draft."
                    : "Scheduling inputs changed. Generate a current draft.",
                HttpStatusCode.Conflict);
    }
}
