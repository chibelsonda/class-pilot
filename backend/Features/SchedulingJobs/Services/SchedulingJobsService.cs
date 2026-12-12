using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schedules.Services;
using ClassPilot.Api.Features.SchedulingJobs.Entities;
using ClassPilot.Api.Features.SchedulingJobs.Requests;
using ClassPilot.Api.Features.SchedulingJobs.Responses;
using ClassPilot.Api.Features.SchedulingJobs.Worker;
using ClassPilot.Api.Features.SchedulingReadiness.Services;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Subscriptions.Services;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingJobs.Services;

public sealed class SchedulingJobsService(
    AppDbContext dbContext, TenantDbAccess tenant, SchedulingReadinessService readiness,
    SchedulingSnapshotBuilder snapshots, SchedulingRevisions revisions, ScheduleDraftWriter drafts,
    SubscriptionsService subscriptions)
{
    private static readonly JsonSerializerOptions SnapshotJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task<IReadOnlyList<SchedulingJobResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var term = await RequireTermAsync(schoolId, academicTermUuid, cancellationToken);
        var jobs = await dbContext.ScheduleGenerationJobs.AsNoTracking()
            .Where(job => job.SchoolId == schoolId && job.AcademicTerm.Uuid == academicTermUuid)
            .OrderByDescending(job => job.CreatedAt)
            .Select(job => new
            {
                job.Uuid, job.Status, job.SolverKind, job.Seed, job.TimeLimitMs, job.ExpectedMeetingCount, job.RegenerationScope,
                job.AttemptCount, job.FailureCode, job.ResultMetrics, job.CancelRequestedAt,
                job.StartedAt, job.CompletedAt, job.CreatedAt, job.InputRevision,
                BaselineUuid = job.BaselineScheduleVersion == null ? (Guid?)null : job.BaselineScheduleVersion.Uuid,
                VersionUuid = job.ScheduleVersion == null ? (Guid?)null : job.ScheduleVersion.Uuid,
                ScopeUuid = dbContext.Teachers.Where(item => item.SchoolId == schoolId && item.Id == job.ScopeTeacherId)
                    .Select(item => (Guid?)item.Uuid).FirstOrDefault()
                    ?? dbContext.Sections.Where(item => item.SchoolId == schoolId && item.Id == job.ScopeSectionId)
                        .Select(item => (Guid?)item.Uuid).FirstOrDefault()
                    ?? dbContext.LearningGroups.Where(item => item.SchoolId == schoolId && item.Id == job.ScopeLearningGroupId)
                        .Select(item => (Guid?)item.Uuid).FirstOrDefault()
            }).ToListAsync(cancellationToken);
        return jobs.Select(item => new SchedulingJobResponse(
            item.Uuid, item.Status, item.SolverKind, item.Seed, item.TimeLimitMs, item.ExpectedMeetingCount,
            item.RegenerationScope, item.BaselineUuid, item.ScopeUuid, item.AttemptCount,
            item.FailureCode, item.VersionUuid, ParseJson(item.ResultMetrics),
            ToNullableDateTimeOffset(item.CancelRequestedAt), ToNullableDateTimeOffset(item.StartedAt),
            ToNullableDateTimeOffset(item.CompletedAt), ToDateTimeOffset(item.CreatedAt),
            item.InputRevision != term.SchedulingInputRevision)).ToArray();
    }

    public async Task<EnqueuedSchedulingJobResponse> EnqueueAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid,
        EnqueueSchedulingJobRequest request, CancellationToken cancellationToken)
    {
        var access = await tenant.RequireMembershipAsync(user, schoolUuid, TenantDbAccess.SchedulingEditors, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockTermAsync(access.SchoolId, academicTermUuid, cancellationToken);
        var baseline = request.BaselineScheduleVersionUuid is Guid baselineUuid
            ? await dbContext.ScheduleVersions.AsNoTracking().Where(item => item.SchoolId == access.SchoolId
                && item.AcademicTermId == term.Id && item.Uuid == baselineUuid)
                .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken)
            : null;
        if (request.BaselineScheduleVersionUuid.HasValue && baseline is null)
            throw new AppException("The baseline schedule was not found in this academic term.");

        var scope = await ResolveScopeAsync(term, request, cancellationToken);
        var existing = await dbContext.ScheduleGenerationJobs.AsNoTracking().SingleOrDefaultAsync(job =>
            job.SchoolId == access.SchoolId && job.RequestedByUserId == access.UserId
            && job.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (existing.AcademicTermId != term.Id || existing.Seed != request.Seed
                || existing.TimeLimitMs != request.TimeLimitMs || existing.RegenerationScope != request.RegenerationScope
                || existing.BaselineScheduleVersionId != baseline || existing.ScopeTeacherId != scope.TeacherId
                || existing.ScopeSectionId != scope.SectionId || existing.ScopeLearningGroupId != scope.GroupId
                || existing.UseAdvancedSolver != request.UseAdvancedSolver)
            {
                throw new AppException("Idempotency key was already used for different generation settings.", HttpStatusCode.Conflict);
            }
            await transaction.CommitAsync(cancellationToken);
            return ToEnqueued(existing);
        }

        if (request.UseAdvancedSolver)
            await subscriptions.RequireAdvancedSolverAsync(access.SchoolId, cancellationToken);
        if (await dbContext.ScheduleGenerationJobs.AnyAsync(job => job.SchoolId == access.SchoolId
            && job.AcademicTermId == term.Id
            && (job.Status == "queued" || job.Status == "leased" || job.Status == "result_ready"), cancellationToken))
            throw new AppException("An active generation job already exists for this academic term.", HttpStatusCode.Conflict);

        var problem = await snapshots.BuildAsync(access.SchoolId, term, request.Seed, request.TimeLimitMs,
            cancellationToken, baseline, request.RegenerationScope, request.ScopeResourceUuid);
        await readiness.RequireReadyAsync(term, problem, cancellationToken);
        var now = DateTime.UtcNow;
        var job = new ScheduleGenerationJob
        {
            SchoolId = access.SchoolId, AcademicTermId = term.Id, RequestedByUserId = access.UserId,
            IdempotencyKey = request.IdempotencyKey, Seed = request.Seed, TimeLimitMs = request.TimeLimitMs,
            ExpectedMeetingCount = problem.Assignments.Sum(item => item.MeetingsPerWeek),
            ProblemSnapshot = JsonSerializer.Serialize(problem, SnapshotJson), InputRevision = problem.InputRevision,
            UseAdvancedSolver = request.UseAdvancedSolver, BaselineScheduleVersionId = baseline,
            RegenerationScope = request.RegenerationScope, ScopeTeacherId = scope.TeacherId,
            ScopeSectionId = scope.SectionId, ScopeLearningGroupId = scope.GroupId,
            AvailableAt = now, CreatedAt = now, UpdatedAt = now
        };
        dbContext.ScheduleGenerationJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToEnqueued(job);
    }

    public async Task<CancelledSchedulingJobResponse> CancelAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid jobUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var job = await LockJobAsync(schoolId, jobUuid, cancellationToken);
        if (job.Status is not ("queued" or "leased" or "result_ready" or "cancelled"))
            throw new AppException("Generation job is already terminal.", HttpStatusCode.Conflict);
        var now = DateTime.UtcNow;
        job.CancelRequestedAt ??= now;
        if (job.Status is "queued" or "result_ready")
        {
            job.Status = "cancelled";
            job.CompletedAt = now;
            job.ResultEntries = null;
        }
        job.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(job.Uuid, job.Status, ToDateTimeOffset(job.CancelRequestedAt.Value));
    }

    public async Task<IReadOnlyList<SchedulingJobPreviewResponse>> PreviewAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid jobUuid, GenerationPreviewQuery query,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        var job = await dbContext.ScheduleGenerationJobs.AsNoTracking().SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == jobUuid, cancellationToken)
            ?? throw NotFound("Generation job was not found.");
        if (job.Status != "result_ready" || string.IsNullOrWhiteSpace(job.ResultEntries)) throw new AppException("Generation job does not have a staged result to preview.", HttpStatusCode.Conflict);
        var term = await dbContext.AcademicTerms.AsNoTracking().SingleAsync(
            item => item.SchoolId == schoolId && item.Id == job.AcademicTermId, cancellationToken);
        SchedulingRevisions.RequireCurrent(term, job.InputRevision);
        var values = ParseJson(job.ResultEntries).EnumerateArray().ToArray();
        var page = values.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray();
        var assignmentUuids = page.Select(item => item.GetProperty("assignment_uuid").GetGuid()).ToArray();
        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Include(item => item.Teacher).Include(item => item.Subject).Include(item => item.Section).Include(item => item.LearningGroup)
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == job.AcademicTermId && assignmentUuids.Contains(item.Uuid)).ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var roomUuids = page.Select(item => item.GetProperty("room_uuid").GetGuid()).ToArray();
        var rooms = await dbContext.Rooms.AsNoTracking().Where(item => item.SchoolId == schoolId && roomUuids.Contains(item.Uuid)).ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var slotUuids = page.SelectMany(item => item.TryGetProperty("time_slot_uuids", out var block) && block.ValueKind == JsonValueKind.Array
                ? block.EnumerateArray().Select(value => value.GetGuid())
                : [item.GetProperty("time_slot_uuid").GetGuid()])
            .Distinct().ToArray();
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking().Where(item => item.SchoolId == schoolId && item.AcademicTermId == job.AcademicTermId && slotUuids.Contains(item.Uuid)).ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var preview = page.Select(item =>
        {
            var assignment = assignments[item.GetProperty("assignment_uuid").GetGuid()];
            var room = rooms[item.GetProperty("room_uuid").GetGuid()];
            var slot = slots[item.GetProperty("time_slot_uuid").GetGuid()];
            var targetUuid = assignment.Section?.Uuid ?? assignment.LearningGroup?.Uuid ?? Guid.Empty;
            var targetName = assignment.Section?.Name ?? assignment.LearningGroup?.Name ?? "Unknown target";
            var end = item.TryGetProperty("time_slot_uuids", out var block) && block.ValueKind == JsonValueKind.Array
                ? block.EnumerateArray().Select(value => slots.GetValueOrDefault(value.GetGuid())?.EndsAtMinute ?? slot.EndsAtMinute).Max()
                : slot.EndsAtMinute;
            return new SchedulingJobPreviewResponse(job.Uuid, assignment.Uuid, item.GetProperty("meeting_index").GetInt32(), assignment.Teacher.Uuid,
                FullName(assignment.Teacher), assignment.Subject.Uuid, assignment.Subject.Code, assignment.Subject.Name,
                assignment.Section is null ? "learning_group" : "section", targetUuid, targetName, room.Uuid, room.Name,
                slot.Uuid, slot.DayOfWeek, slot.StartsAtMinute, end, item.TryGetProperty("is_locked", out var locked) && locked.GetBoolean(), values.LongLength);
        }).ToArray();
        await transaction.CommitAsync(cancellationToken);
        return preview;
    }

    public async Task<FinalizedSchedulingJobResponse> FinalizeAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid jobUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        var termUuid = await dbContext.ScheduleGenerationJobs.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.Uuid == jobUuid)
            .Select(item => (Guid?)item.AcademicTerm.Uuid).SingleOrDefaultAsync(cancellationToken)
            ?? throw NotFound("Generation job was not found.");
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockTermAsync(schoolId, termUuid, cancellationToken);
        var job = await LockJobAsync(schoolId, jobUuid, cancellationToken);
        if (job.Status == "completed" && job.ScheduleVersionId is long versionId)
        {
            var saved = await dbContext.ScheduleVersions.AsNoTracking().SingleAsync(
                item => item.SchoolId == schoolId && item.Id == versionId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new(job.Uuid, job.Status, saved.Uuid, saved.VersionNumber);
        }
        if (job.Status != "result_ready" || string.IsNullOrWhiteSpace(job.ResultEntries))
            throw new AppException("Generation job does not have a feasible result ready to save.", HttpStatusCode.Conflict);
        SchedulingRevisions.RequireCurrent(term, job.InputRevision);
        if (job.UseAdvancedSolver)
            await subscriptions.RequireAdvancedSolverAsync(schoolId, cancellationToken);

        var problem = SchedulingProblem.Parse(job.ProblemSnapshot);
        if (problem.SchoolUuid != schoolUuid || problem.AcademicTermUuid != termUuid)
            throw new AppException("The snapshot is no longer valid for this academic term.", HttpStatusCode.Conflict);

        var results = JsonSerializer.Deserialize<GeneratedEntry[]>(job.ResultEntries, SnapshotJson);
        if (results is null || results.Length != job.ExpectedMeetingCount
            || results.Any(entry => entry.TimeSlotUuids is not { Count: > 0 }))
            throw new AppException("The staged result is incomplete.");
        var entries = results.Select(entry => new SchedulingResultValidator.Placement(
            entry.AssignmentUuid, entry.MeetingIndex, entry.RoomUuid, entry.TimeSlotUuid, entry.IsLocked, entry.TimeSlotUuids)).ToArray();
        var version = await drafts.SaveAsync(term, user.UserId, problem, entries, job.ResultMetrics, cancellationToken, job);
        await transaction.CommitAsync(cancellationToken);
        return new(job.Uuid, job.Status, version.Uuid, version.VersionNumber);
    }

    public async Task<SavedBrowserScheduleResponse> SaveBrowserDraftAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid,
        SaveBrowserScheduleRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockTermAsync(schoolId, academicTermUuid, cancellationToken);
        var requestHash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new { request.Seed, request.InputRevision, request.ExpectedMeetingCount, request.Entries })));
        var existing = await dbContext.ScheduleVersions.FromSqlInterpolated($"""
            SELECT * FROM app.schedule_versions
            WHERE school_id = {schoolId} AND academic_term_id = {term.Id} AND created_by = {user.UserId}
              AND generation_metadata->>'source' = 'browser'
              AND generation_metadata->>'idempotency_key' = {request.IdempotencyKey.ToString()}
            ORDER BY version_number LIMIT 1
            """).AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            var metadata = ParseJson(existing.GenerationMetadata);
            if (!metadata.TryGetProperty("entries_hash", out var hash) || hash.GetString() != requestHash)
                throw new AppException("Idempotency key was already used for different browser generation input.",
                    HttpStatusCode.Conflict);
            await transaction.CommitAsync(cancellationToken);
            return ToBrowserResponse(existing, request.ExpectedMeetingCount);
        }
        SchedulingRevisions.RequireCurrent(term, request.InputRevision);

        var problem = await snapshots.BuildAsync(schoolId, term, request.Seed, 15_000, cancellationToken);
        await readiness.RequireReadyAsync(term, problem, cancellationToken);
        var entries = request.Entries.Select(entry => new SchedulingResultValidator.Placement(
            entry.AssignmentUuid, entry.MeetingIndex, entry.RoomUuid, entry.TimeSlotUuid, entry.IsLocked, entry.TimeSlotUuids)).ToArray();
        var generationMetadata = JsonSerializer.Serialize(new
        {
            source = "browser", idempotency_key = request.IdempotencyKey, entries_hash = requestHash
        });
        var version = await drafts.SaveAsync(term, user.UserId, problem, entries, generationMetadata, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToBrowserResponse(version, request.ExpectedMeetingCount);
    }

    public async Task<JsonElement> GetSchedulingProblemAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, int seed,
        int timeLimitMs, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        if (timeLimitMs is < 1000 or > 300000)
            throw new AppException("Time limit must be between 1000 and 300000 milliseconds.");
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockTermAsync(schoolId, academicTermUuid, cancellationToken);
        var problem = await snapshots.BuildAsync(schoolId, term, seed, timeLimitMs, cancellationToken);
        await readiness.RequireReadyAsync(term, problem, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return JsonSerializer.SerializeToElement(problem, SnapshotJson);
    }

    private async Task<ScopeIds> ResolveScopeAsync(
        AcademicTerm term, EnqueueSchedulingJobRequest request, CancellationToken cancellationToken)
    {
        if (request.RegenerationScope == "full") return new(null, null, null);
        if (request.RegenerationScope == "teacher")
        {
            var teacherId = await dbContext.Teachers.Where(item => item.SchoolId == term.SchoolId
                && item.Uuid == request.ScopeResourceUuid && item.IsActive && item.ArchivedAt == null)
                .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken);
            if (teacherId.HasValue) return new(teacherId, null, null);
        }
        if (request.RegenerationScope == "section")
        {
            var sectionId = await dbContext.Sections.Where(item => item.SchoolId == term.SchoolId
                && item.SchoolYearId == term.SchoolYearId && item.Uuid == request.ScopeResourceUuid && item.IsActive)
                .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken);
            if (sectionId.HasValue) return new(null, sectionId, null);
            var groupId = await dbContext.LearningGroups.Where(item => item.SchoolId == term.SchoolId
                && item.SchoolYearId == term.SchoolYearId && (item.AcademicTermId == null || item.AcademicTermId == term.Id)
                && item.Uuid == request.ScopeResourceUuid && item.IsActive && item.ArchivedAt == null)
                .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken);
            if (groupId.HasValue) return new(null, null, groupId);
        }
        throw new AppException("The scope resource was not found in this academic term.");
    }

    private async Task<ScheduleGenerationJob> LockJobAsync(long schoolId, Guid jobUuid, CancellationToken cancellationToken) =>
        (await dbContext.ScheduleGenerationJobs.FromSqlInterpolated($"""
            SELECT * FROM app.schedule_generation_jobs WHERE school_id = {schoolId} AND uuid = {jobUuid} FOR UPDATE
            """).ToListAsync(cancellationToken)).SingleOrDefault() ?? throw NotFound("Generation job was not found.");

    private async Task<AcademicTerm> RequireTermAsync(long schoolId, Guid termUuid, CancellationToken cancellationToken) =>
        await dbContext.AcademicTerms.AsNoTracking().SingleOrDefaultAsync(
            item => item.SchoolId == schoolId && item.Uuid == termUuid && item.ArchivedAt == null, cancellationToken)
        ?? throw NotFound("Academic term was not found in this school.");

    private static EnqueuedSchedulingJobResponse ToEnqueued(ScheduleGenerationJob job) =>
        new(job.Uuid, job.Status, job.SolverKind, ToDateTimeOffset(job.CreatedAt));

    private static SavedBrowserScheduleResponse ToBrowserResponse(ClassPilot.Api.Features.Schedules.Entities.ScheduleVersion version, int count) =>
        new(version.Uuid, version.Status, version.VersionNumber, version.Revision, count,
            ToDateTimeOffset(version.CreatedAt), ToNullableDateTimeOffset(version.PublishedAt));

    private static JsonElement ParseJson(string value)
    {
        using var document = JsonDocument.Parse(value);
        return document.RootElement.Clone();
    }

    private static string FullName(ClassPilot.Api.Features.Teachers.Entities.Teacher teacher) =>
        string.Join(' ', new[] { teacher.FirstName, teacher.MiddleName, teacher.LastName }
            .Where(value => !string.IsNullOrWhiteSpace(value)));

    private static DateTimeOffset ToDateTimeOffset(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    private static DateTimeOffset? ToNullableDateTimeOffset(DateTime? value) =>
        value is DateTime date ? ToDateTimeOffset(date) : null;
    private static AppException NotFound(string message) => new(message, HttpStatusCode.NotFound);
    private sealed record ScopeIds(long? TeacherId, long? SectionId, long? GroupId);
}
