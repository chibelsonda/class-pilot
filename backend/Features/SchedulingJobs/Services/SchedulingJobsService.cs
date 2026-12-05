using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NpgsqlTypes;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.SchedulingJobs.Entities;
using ClassPilot.Api.Features.SchedulingJobs.Requests;
using ClassPilot.Api.Features.SchedulingJobs.Responses;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.SchedulingReadiness.Services;
using ClassPilot.Api.Features.Schedules.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingJobs.Services;

public sealed class SchedulingJobsService(
    AppDbContext dbContext,
    SchedulingReadinessService readinessService)
{
    public async Task<IReadOnlyList<SchedulingJobResponse>> ListAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken)
    {
        var access = await RequireGenerateAccessAsync(user, schoolUuid, cancellationToken);
        var termId = await RequireTermIdAsync(access.SchoolId, academicTermUuid, cancellationToken);
        var jobs = await dbContext.ScheduleGenerationJobs.AsNoTracking()
            .Include(job => job.BaselineScheduleVersion)
            .Include(job => job.ScheduleVersion)
            .Where(job => job.SchoolId == access.SchoolId && job.AcademicTermId == termId)
            .OrderByDescending(job => job.CreatedAt).ToListAsync(cancellationToken);
        return jobs.Select(job => new SchedulingJobResponse(
            job.Uuid, job.Status, job.SolverKind, job.Seed, job.TimeLimitMs, job.RegenerationScope,
            GetUuid(job.BaselineScheduleVersionId, job.BaselineScheduleVersion),
            GetScopeUuid(job), job.AttemptCount, job.FailureCode,
            GetUuid(job.ScheduleVersionId, job.ScheduleVersion), ParseJson(job.ResultMetrics),
            ToNullableDateTimeOffset(job.CancelRequestedAt), ToNullableDateTimeOffset(job.StartedAt),
            ToNullableDateTimeOffset(job.CompletedAt), ToDateTimeOffset(job.CreatedAt))).ToArray();
    }

    public async Task<EnqueuedSchedulingJobResponse> EnqueueAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid,
        EnqueueSchedulingJobRequest request, CancellationToken cancellationToken)
    {
        var access = await RequireGenerateAccessAsync(user, schoolUuid, cancellationToken);
        if (request.TimeLimitMs is < 1000 or > 300000) throw new AppException("Time limit is invalid.");
        if (request.RegenerationScope is not ("full" or "teacher" or "section")) throw new AppException("Regeneration scope is invalid.");
        var term = await dbContext.AcademicTerms.SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId
            && item.Uuid == academicTermUuid && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Academic term was not found in this school.");
        var readinessErrors = (await readinessService.GetAsync(
                user, schoolUuid, academicTermUuid, cancellationToken))
            .Count(item => item.Severity == "error");
        if (readinessErrors > 0)
        {
            throw new AppException(
                $"Resolve {readinessErrors} scheduling readiness error(s) before queuing a generation job.");
        }
        var userId = access.UserId;
        var existing = await dbContext.ScheduleGenerationJobs.SingleOrDefaultAsync(job =>
            job.SchoolId == access.SchoolId && job.RequestedByUserId == userId
            && job.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            if (existing.AcademicTermId != term.Id || existing.Seed != request.Seed
                || existing.TimeLimitMs != request.TimeLimitMs || existing.RegenerationScope != request.RegenerationScope)
                throw new AppException("Idempotency key was already used for different generation settings.");
            return new(existing.Uuid, existing.Status, existing.SolverKind, ToDateTimeOffset(existing.CreatedAt));
        }
        if (await dbContext.ScheduleGenerationJobs.AnyAsync(job => job.SchoolId == access.SchoolId
            && job.AcademicTermId == term.Id
            && (job.Status == "queued" || job.Status == "leased" || job.Status == "result_ready"), cancellationToken))
            throw new AppException("An active generation job already exists for this academic term.", HttpStatusCode.Conflict);

        var baseline = request.BaselineScheduleVersionUuid.HasValue
            ? await dbContext.ScheduleVersions.SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId
                && item.AcademicTermId == term.Id && item.Uuid == request.BaselineScheduleVersionUuid.Value, cancellationToken)
            : null;
        if (request.RegenerationScope != "full" && baseline is null)
            throw new AppException("Partial regeneration requires a baseline schedule version and scope resource.");
        if (request.RegenerationScope == "full" && request.ScopeResourceUuid is not null)
            throw new AppException("Full generation cannot select a scope resource.");

        var scope = await ResolveScopeAsync(access.SchoolId, term.Id, request, cancellationToken);
        var snapshot = await BuildSnapshotAsync(
            access.SchoolId, term, request.Seed, request.TimeLimitMs, baseline?.Id, cancellationToken);
        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Where(item => item.SchoolId == access.SchoolId && item.AcademicTermId == term.Id
                && item.IsActive && item.ArchivedAt == null).Select(item => item.MeetingsPerWeek).ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var job = new ScheduleGenerationJob
        {
            SchoolId = access.SchoolId,
            AcademicTermId = term.Id,
            RequestedByUserId = userId,
            IdempotencyKey = request.IdempotencyKey,
            Seed = request.Seed,
            TimeLimitMs = request.TimeLimitMs,
            ExpectedMeetingCount = assignments.Sum(item => item),
            ProblemSnapshot = snapshot.GetRawText(),
            BaselineScheduleVersionId = baseline?.Id,
            RegenerationScope = request.RegenerationScope,
            ScopeTeacherId = scope.TeacherId,
            ScopeSectionId = scope.SectionId,
            ScopeLearningGroupId = scope.LearningGroupId,
            AvailableAt = now,
            CreatedAt = now,
            UpdatedAt = now
        };
        if (job.ExpectedMeetingCount is < 1 or > 10000) throw new AppException("Scheduling snapshot does not contain a valid meeting count.");
        dbContext.ScheduleGenerationJobs.Add(job);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(job.Uuid, job.Status, job.SolverKind, ToDateTimeOffset(job.CreatedAt));
    }

    public async Task<CancelledSchedulingJobResponse> CancelAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid jobUuid, CancellationToken cancellationToken)
    {
        var access = await RequireGenerateAccessAsync(user, schoolUuid, cancellationToken);
        var job = await dbContext.ScheduleGenerationJobs.SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == jobUuid, cancellationToken)
            ?? throw NotFound("Generation job was not found.");
        if (job.Status is not ("queued" or "leased" or "result_ready")) throw new AppException("Generation job is already terminal.", HttpStatusCode.Conflict);
        var now = DateTime.UtcNow;
        job.CancelRequestedAt ??= now;
        if (job.Status is "queued" or "result_ready") { job.Status = "cancelled"; job.CompletedAt = now; job.ResultEntries = null; }
        job.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(job.Uuid, job.Status, ToDateTimeOffset(job.CancelRequestedAt.Value));
    }

    public async Task<IReadOnlyList<SchedulingJobPreviewResponse>> PreviewAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid jobUuid, GenerationPreviewQuery query,
        CancellationToken cancellationToken)
    {
        var access = await RequireGenerateAccessAsync(user, schoolUuid, cancellationToken);
        var job = await dbContext.ScheduleGenerationJobs.AsNoTracking().SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == jobUuid, cancellationToken)
            ?? throw NotFound("Generation job was not found.");
        if (job.Status != "result_ready" || string.IsNullOrWhiteSpace(job.ResultEntries)) throw new AppException("Generation job does not have a staged result to preview.", HttpStatusCode.Conflict);
        var values = ParseJson(job.ResultEntries).EnumerateArray().ToArray();
        var page = values.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray();
        var assignmentUuids = page.Select(item => item.GetProperty("assignment_uuid").GetGuid()).ToArray();
        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Include(item => item.Teacher).Include(item => item.Subject).Include(item => item.Section).Include(item => item.LearningGroup)
            .Where(item => item.SchoolId == access.SchoolId && item.AcademicTermId == job.AcademicTermId && assignmentUuids.Contains(item.Uuid)).ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var roomUuids = page.Select(item => item.GetProperty("room_uuid").GetGuid()).ToArray();
        var rooms = await dbContext.Rooms.AsNoTracking().Where(item => item.SchoolId == access.SchoolId && roomUuids.Contains(item.Uuid)).ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var slotUuids = page.SelectMany(item => item.TryGetProperty("time_slot_uuids", out var block) && block.ValueKind == JsonValueKind.Array
                ? block.EnumerateArray().Select(value => value.GetGuid())
                : [item.GetProperty("time_slot_uuid").GetGuid()])
            .Distinct().ToArray();
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking().Where(item => item.SchoolId == access.SchoolId && slotUuids.Contains(item.Uuid)).ToDictionaryAsync(item => item.Uuid, cancellationToken);
        return page.Select(item =>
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
    }

    public async Task<FinalizedSchedulingJobResponse> FinalizeAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid jobUuid, CancellationToken cancellationToken)
    {
        var access = await RequireGenerateAccessAsync(user, schoolUuid, cancellationToken);
        var job = await dbContext.ScheduleGenerationJobs.SingleOrDefaultAsync(item => item.SchoolId == access.SchoolId && item.Uuid == jobUuid, cancellationToken)
            ?? throw NotFound("Generation job was not found.");
        if (job.Status != "result_ready" || string.IsNullOrWhiteSpace(job.ResultEntries)) throw new AppException("Generation job does not have a feasible result ready to finalize.", HttpStatusCode.Conflict);
        var entries = ParseJson(job.ResultEntries).EnumerateArray().ToArray();
        if (entries.Length != job.ExpectedMeetingCount) throw new AppException("Generated schedule entry count does not match the expected meeting count.");
        var validatedEntries = await ValidateGeneratedEntriesAsync(access.SchoolId, job.AcademicTermId, entries, cancellationToken);
        var version = await PersistValidatedScheduleAsync(
            access.SchoolId, job.AcademicTermId, user.UserId, job.Seed,
            string.IsNullOrWhiteSpace(job.ResultMetrics) ? "{}" : job.ResultMetrics,
            validatedEntries, cancellationToken, generationJob: job);
        return new(job.Uuid, job.Status, version.Uuid, version.VersionNumber);
    }

    public async Task<SavedBrowserScheduleResponse> SaveBrowserDraftAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid academicTermUuid,
        SaveBrowserScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var access = await RequireGenerateAccessAsync(user, schoolUuid, cancellationToken);
        var term = await dbContext.AcademicTerms.SingleOrDefaultAsync(item =>
                item.SchoolId == access.SchoolId && item.Uuid == academicTermUuid
                && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Academic term was not found in this school.");
        var readinessErrors = (await readinessService.GetAsync(
                user, schoolUuid, academicTermUuid, cancellationToken))
            .Count(item => item.Severity == "error");
        if (readinessErrors > 0)
        {
            throw new AppException(
                $"Resolve {readinessErrors} scheduling readiness error(s) before saving a draft.");
        }
        if (request.Entries.Any(entry => entry.IsLocked))
        {
            throw new AppException(
                "Browser drafts cannot introduce locked entries without a locked baseline.");
        }

        var entries = request.Entries.Select(entry => JsonSerializer.SerializeToElement(new
        {
            assignment_uuid = entry.AssignmentUuid,
            meeting_index = entry.MeetingIndex,
            time_slot_uuid = entry.TimeSlotUuid,
            time_slot_uuids = entry.TimeSlotUuids,
            room_uuid = entry.RoomUuid,
            is_locked = entry.IsLocked
        })).ToArray();
        var requestFingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new { request.Seed, request.ExpectedMeetingCount, request.Entries }))));
        var validatedEntries = await ValidateGeneratedEntriesAsync(
            access.SchoolId, term.Id, entries, cancellationToken);
        var metadata = JsonSerializer.Serialize(new
        {
            source = "browser",
            idempotency_key = request.IdempotencyKey,
            entries_hash = requestFingerprint,
            seed = request.Seed,
            expected_meeting_count = request.ExpectedMeetingCount
        });
        var version = await PersistValidatedScheduleAsync(
            access.SchoolId, term.Id, user.UserId, request.Seed, metadata,
            validatedEntries, cancellationToken, request.IdempotencyKey, requestFingerprint);
        return new(
            version.Uuid,
            version.Status,
            version.VersionNumber,
            version.Revision,
            validatedEntries.Count,
            ToDateTimeOffset(version.CreatedAt),
            version.PublishedAt.HasValue ? ToDateTimeOffset(version.PublishedAt.Value) : null);
    }

    public async Task<JsonElement> GetSchedulingProblemAsync(
        AuthenticatedUser user,
        Guid schoolUuid,
        Guid academicTermUuid,
        int seed,
        int timeLimitMs,
        CancellationToken cancellationToken)
    {
        var access = await RequireGenerateAccessAsync(user, schoolUuid, cancellationToken);
        if (timeLimitMs is < 1000 or > 300000)
        {
            throw new AppException("Time limit must be between 1000 and 300000 milliseconds.");
        }
        var term = await dbContext.AcademicTerms.SingleOrDefaultAsync(item =>
                item.SchoolId == access.SchoolId && item.Uuid == academicTermUuid
                && item.ArchivedAt == null,
            cancellationToken)
            ?? throw new AppException("Academic term was not found in this school.");
        var readinessErrors = (await readinessService.GetAsync(
                user, schoolUuid, academicTermUuid, cancellationToken))
            .Count(item => item.Severity == "error");
        if (readinessErrors > 0)
        {
            throw new AppException(
                $"Resolve {readinessErrors} scheduling readiness error(s) before generation.");
        }
        return await BuildSnapshotAsync(
            access.SchoolId, term, seed, timeLimitMs, null, cancellationToken);
    }

    private async Task<IReadOnlyList<ValidatedGeneratedEntry>> ValidateGeneratedEntriesAsync(
        long schoolId, long termId, IReadOnlyList<JsonElement> entries, CancellationToken cancellationToken)
    {
        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Include(item => item.Teacher).Include(item => item.Subject).Include(item => item.Section).Include(item => item.LearningGroup)
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == termId && item.IsActive && item.ArchivedAt == null)
            .ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var rooms = await dbContext.Rooms.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.IsActive).ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == termId && item.SlotType == "instructional" && item.IsActive && item.ArchivedAt == null)
            .ToDictionaryAsync(item => item.Uuid, cancellationToken);
        var sectionIdsByGroup = await dbContext.LearningGroupSections.AsNoTracking()
            .Where(item => item.SchoolId == schoolId)
            .GroupBy(item => item.LearningGroupId)
            .ToDictionaryAsync(group => group.Key, group => group.Select(item => item.SectionId).ToArray(), cancellationToken);
        var sectionCounts = await dbContext.Sections.AsNoTracking().Where(item => item.SchoolId == schoolId)
            .ToDictionaryAsync(item => item.Id, item => item.StudentCount, cancellationToken);
        var seenMeetings = new HashSet<(long AssignmentId, short MeetingIndex)>();
        var placements = new List<ValidatedGeneratedEntry>(entries.Count);
        foreach (var item in entries)
        {
            if (item.ValueKind != JsonValueKind.Object)
                throw new AppException("Every generated schedule entry must be a JSON object.");
            var assignmentUuid = item.GetProperty("assignment_uuid").GetGuid();
            var assignment = assignments.GetValueOrDefault(assignmentUuid)
                ?? throw new AppException("Generated entry references an invalid assignment.");
            var meetingIndex = item.GetProperty("meeting_index").GetInt16();
            if (meetingIndex < 0 || meetingIndex >= assignment.MeetingsPerWeek || !seenMeetings.Add((assignment.Id, meetingIndex)))
                throw new AppException("Generated entry references an invalid or duplicate assignment meeting.");
            var room = rooms.GetValueOrDefault(item.GetProperty("room_uuid").GetGuid())
                ?? throw new AppException("Generated entry references an unavailable room.");
            var slotUuids = item.TryGetProperty("time_slot_uuids", out var block)
                ? block.ValueKind == JsonValueKind.Array ? block.EnumerateArray().Select(value => value.GetGuid()).ToArray() : throw new AppException("Generated entry time-slot block must be an array.")
                : [item.GetProperty("time_slot_uuid").GetGuid()];
            if (slotUuids.Length != Math.Max(assignment.ConsecutivePeriods, (short)1)
                || slotUuids[0] != item.GetProperty("time_slot_uuid").GetGuid())
                throw new AppException("Generated entry does not contain the required consecutive slot count.");
            var blockSlots = slotUuids.Select(uuid => slots.GetValueOrDefault(uuid)
                ?? throw new AppException("Generated entry references an unavailable time slot.")).ToArray();
            if (blockSlots.Any(slot => slot.DayOfWeek != blockSlots[0].DayOfWeek || slot.ShiftId != blockSlots[0].ShiftId)
                || blockSlots.Zip(blockSlots.Skip(1), (first, next) => first.EndsAtMinute == next.StartsAtMinute).Any(value => !value)
                || blockSlots[^1].EndsAtMinute - blockSlots[0].StartsAtMinute != assignment.MeetingDurationMinutes)
                throw new AppException("Generated entry is not a valid consecutive time-slot block.");
            var blockEndMinute = blockSlots[^1].EndsAtMinute;
            var sectionIds = assignment.SectionId.HasValue
                ? [assignment.SectionId.Value]
                : assignment.LearningGroupId.HasValue && sectionIdsByGroup.TryGetValue(assignment.LearningGroupId.Value, out var groupSectionIds)
                    ? groupSectionIds : [];
            var shiftCount = await dbContext.SectionShiftAssignments.AsNoTracking()
                .CountAsync(candidate => candidate.AcademicTermId == termId && sectionIds.Contains(candidate.SectionId) && candidate.ShiftId == blockSlots[0].ShiftId, cancellationToken);
            if (shiftCount != sectionIds.Length)
                throw new AppException("Generated entry is outside the section or learning-group shift.");
            var studentCount = sectionIds.Sum(sectionId => sectionCounts.GetValueOrDefault(sectionId));
            if (room.Capacity < studentCount)
                throw new AppException("Room capacity is insufficient for the assignment.");
            var requiredRoomType = string.IsNullOrWhiteSpace(assignment.RequiredRoomType) ? assignment.Subject.RequiredRoomType : assignment.RequiredRoomType;
            if (!string.IsNullOrWhiteSpace(requiredRoomType) && !string.Equals(room.RoomType, requiredRoomType, StringComparison.OrdinalIgnoreCase))
                throw new AppException("Room type does not satisfy the assignment requirement.");
            if (!await dbContext.TeacherAvailabilityWindows.AsNoTracking().AnyAsync(window => window.SchoolId == schoolId && window.AcademicTermId == termId && window.TeacherId == assignment.TeacherId && window.DayOfWeek == blockSlots[0].DayOfWeek && (window.AvailabilityType == "available" || window.AvailabilityType == "preferred") && window.ArchivedAt == null && window.StartsAtMinute <= blockSlots[0].StartsAtMinute && window.EndsAtMinute >= blockEndMinute, cancellationToken))
                throw new AppException("Teacher is unavailable for a generated entry.");
            placements.Add(new ValidatedGeneratedEntry(assignment, room, blockSlots[0], meetingIndex, blockSlots[0].DayOfWeek, blockSlots[0].StartsAtMinute, blockEndMinute, sectionIds, item.TryGetProperty("is_locked", out var locked) && locked.GetBoolean()));
        }
        var expectedMeetings = assignments.Values.Sum(item => item.MeetingsPerWeek);
        if (seenMeetings.Count != expectedMeetings || assignments.Values.Any(assignment => placements.Count(item => item.Assignment.Id == assignment.Id) != assignment.MeetingsPerWeek))
            throw new AppException("Generated schedule is incomplete.");
        var resourcePlacements = placements.SelectMany(item =>
        {
            var resources = new List<ResourcePlacement>
            {
                new("teacher", item.Assignment.TeacherId, item.DayOfWeek, item.StartsAtMinute, item.EndsAtMinute),
                new("room", item.Room.Id, item.DayOfWeek, item.StartsAtMinute, item.EndsAtMinute)
            };
            resources.AddRange(item.SectionIds.Select(id => new ResourcePlacement("section", id, item.DayOfWeek, item.StartsAtMinute, item.EndsAtMinute)));
            return resources;
        }).ToArray();
        if (resourcePlacements.GroupBy(item => new { item.Kind, item.Id, item.DayOfWeek }).SelectMany(group => group.SelectMany((left, index) => group.Skip(index + 1).Where(right => left.StartsAtMinute < right.EndsAtMinute && right.StartsAtMinute < left.EndsAtMinute))).Any())
            throw new AppException("Generated schedule contains a teacher, room, or section collision.");
        if (placements.GroupBy(item => new { item.Assignment.TeacherId, item.DayOfWeek }).Any(group => group.Sum(item => item.EndsAtMinute - item.StartsAtMinute) > group.First().Assignment.Teacher.MaxDailyMinutes)
            || placements.GroupBy(item => item.Assignment.TeacherId).Any(group => group.Sum(item => item.EndsAtMinute - item.StartsAtMinute) > group.First().Assignment.Teacher.MaxWeeklyMinutes))
            throw new AppException("Generated schedule exceeds a teacher workload limit.");
        return placements;
    }

    private void AddResourceBooking(ScheduleVersion version, ScheduleEntry entry, string resourceKind, long resourceId, short dayOfWeek, short startsAtMinute, short endsAtMinute) =>
        dbContext.ScheduleResourceBookings.Add(new ScheduleResourceBooking
        {
            ScheduleVersionId = version.Id,
            SchoolId = version.SchoolId,
            ScheduleEntryId = entry.Id,
            ResourceKind = resourceKind,
            ResourceId = resourceId,
            DayOfWeek = dayOfWeek,
            MinuteRange = new NpgsqlRange<int>(startsAtMinute, true, endsAtMinute, false)
        });

    private async Task<ScheduleVersion> PersistValidatedScheduleAsync(
        long schoolId,
        long termId,
        Guid userUuid,
        int seed,
        string generationMetadata,
        IReadOnlyList<ValidatedGeneratedEntry> validatedEntries,
        CancellationToken cancellationToken,
        Guid? browserIdempotencyKey = null,
        string? browserRequestFingerprint = null,
        ScheduleGenerationJob? generationJob = null)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        if (browserIdempotencyKey.HasValue)
        {
            var existingVersion = await FindIdempotentBrowserVersionAsync(
                schoolId, termId, browserIdempotencyKey.Value, cancellationToken);
            if (existingVersion is not null)
            {
                if (browserRequestFingerprint is not null
                    && !HasBrowserRequestFingerprint(existingVersion, browserRequestFingerprint))
                {
                    throw new AppException(
                        "Idempotency key was already used for different browser generation input.",
                        HttpStatusCode.Conflict);
                }
                await transaction.CommitAsync(cancellationToken);
                return existingVersion;
            }
        }

        var now = DateTime.UtcNow;
        var versionNumber = (await dbContext.ScheduleVersions
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == termId)
            .MaxAsync(item => (int?)item.VersionNumber, cancellationToken) ?? 0) + 1;
        var version = new ScheduleVersion
        {
            SchoolId = schoolId,
            AcademicTermId = termId,
            VersionNumber = versionNumber,
            Seed = seed,
            CreatedBy = userUuid,
            GenerationMetadata = generationMetadata,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.ScheduleVersions.Add(version);
        await dbContext.SaveChangesAsync(cancellationToken);

        var scheduleEntries = validatedEntries.Select(generated => new ScheduleEntry
        {
            SchoolId = schoolId,
            ScheduleVersionId = version.Id,
            TeachingAssignmentId = generated.Assignment.Id,
            RoomId = generated.Room.Id,
            ScheduleTimeSlotId = generated.FirstSlot.Id,
            MeetingIndex = generated.MeetingIndex,
            DayOfWeek = generated.DayOfWeek,
            StartsAtMinute = generated.StartsAtMinute,
            EndsAtMinute = generated.EndsAtMinute,
            IsLocked = generated.IsLocked,
            CreatedAt = now,
            UpdatedAt = now
        }).ToArray();
        dbContext.ScheduleEntries.AddRange(scheduleEntries);
        await dbContext.SaveChangesAsync(cancellationToken);
        foreach (var pair in validatedEntries.Zip(scheduleEntries))
        {
            var generated = pair.First;
            var entry = pair.Second;
            AddResourceBooking(version, entry, "teacher", generated.Assignment.TeacherId,
                generated.DayOfWeek, generated.StartsAtMinute, generated.EndsAtMinute);
            AddResourceBooking(version, entry, "room", generated.Room.Id,
                generated.DayOfWeek, generated.StartsAtMinute, generated.EndsAtMinute);
            if (generated.Assignment.LearningGroupId.HasValue)
            {
                AddResourceBooking(version, entry, "learning_group",
                    generated.Assignment.LearningGroupId.Value, generated.DayOfWeek,
                    generated.StartsAtMinute, generated.EndsAtMinute);
            }
            foreach (var sectionId in generated.SectionIds)
            {
                AddResourceBooking(version, entry, "section", sectionId, generated.DayOfWeek,
                    generated.StartsAtMinute, generated.EndsAtMinute);
            }
        }
        if (generationJob is not null)
        {
            generationJob.Status = "completed";
            generationJob.ScheduleVersionId = version.Id;
            generationJob.ResultEntries = null;
            generationJob.CompletedAt = now;
            generationJob.UpdatedAt = now;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return version;
    }

    private async Task<ScheduleVersion?> FindIdempotentBrowserVersionAsync(
        long schoolId,
        long termId,
        Guid idempotencyKey,
        CancellationToken cancellationToken)
    {
        var versions = await dbContext.ScheduleVersions.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == termId)
            .OrderByDescending(item => item.VersionNumber)
            .Select(item => new
            {
                Version = item,
                item.GenerationMetadata
            })
            .Take(25)
            .ToListAsync(cancellationToken);
        foreach (var candidate in versions)
        {
            try
            {
                using var document = JsonDocument.Parse(candidate.GenerationMetadata);
                if (document.RootElement.TryGetProperty("source", out var source)
                    && source.GetString() == "browser"
                    && document.RootElement.TryGetProperty("idempotency_key", out var key)
                    && key.GetGuid() == idempotencyKey)
                {
                    return candidate.Version;
                }
            }
            catch (JsonException)
            {
                // Legacy metadata is not an idempotency record.
            }
        }
        return null;
    }

    private static bool HasBrowserRequestFingerprint(
        ScheduleVersion version,
        string expectedFingerprint)
    {
        try
        {
            using var document = JsonDocument.Parse(version.GenerationMetadata);
            return document.RootElement.TryGetProperty("entries_hash", out var hash)
                && hash.GetString() == expectedFingerprint;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private async Task<JsonElement> BuildSnapshotAsync(
        long schoolId,
        ClassPilot.Api.Features.Schools.Entities.AcademicTerm term,
        int seed,
        int timeLimitMs,
        long? baselineVersionId,
        CancellationToken cancellationToken)
    {
        var schoolYearUuid = await dbContext.SchoolYears.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.Id == term.SchoolYearId)
            .Select(item => item.Uuid)
            .SingleAsync(cancellationToken);
        var schoolUuid = await dbContext.Schools.AsNoTracking()
            .Where(item => item.Id == schoolId)
            .Select(item => item.Uuid)
            .SingleAsync(cancellationToken);
        var assignments = await dbContext.TeachingAssignments.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && item.IsActive && item.ArchivedAt == null)
            .Include(item => item.Teacher).ThenInclude(item => item.Specializations)
            .ThenInclude(item => item.Subject)
            .Include(item => item.Subject)
            .Include(item => item.Section)
            .Include(item => item.LearningGroup)
            .Include(item => item.PreferredRoom)
            .ToListAsync(cancellationToken);
        var teacherIds = assignments.Select(item => item.TeacherId).Distinct().ToArray();
        var teachers = await dbContext.Teachers.AsNoTracking()
            .Where(item => teacherIds.Contains(item.Id) && item.IsActive && item.ArchivedAt == null)
            .Include(item => item.Specializations).ThenInclude(item => item.Subject)
            .OrderBy(item => item.LastName).ThenBy(item => item.FirstName)
            .ToListAsync(cancellationToken);
        var teacherAvailability = await dbContext.TeacherAvailabilityWindows.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && teacherIds.Contains(item.TeacherId) && item.ArchivedAt == null
                && (item.AvailabilityType == "available" || item.AvailabilityType == "preferred"))
            .OrderBy(item => item.DayOfWeek).ThenBy(item => item.StartsAtMinute)
            .ToListAsync(cancellationToken);
        var rooms = await dbContext.Rooms.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.IsActive)
            .OrderBy(item => item.Code)
            .ToListAsync(cancellationToken);
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && item.IsActive && item.ArchivedAt == null && item.SlotType == "instructional")
            .Include(item => item.Shift)
            .OrderBy(item => item.DayOfWeek).ThenBy(item => item.StartsAtMinute)
            .ThenBy(item => item.Sequence)
            .ToListAsync(cancellationToken);
        var sectionShiftAssignments = await dbContext.SectionShiftAssignments.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id)
            .ToListAsync(cancellationToken);
        var learningGroupIds = assignments.Where(item => item.LearningGroupId.HasValue)
            .Select(item => item.LearningGroupId!.Value).Distinct().ToArray();
        var groupMembers = await (
            from member in dbContext.LearningGroupSections.AsNoTracking()
            join section in dbContext.Sections.AsNoTracking() on member.SectionId equals section.Id
            where member.SchoolId == schoolId && learningGroupIds.Contains(member.LearningGroupId)
            select new
            {
                member.LearningGroupId,
                section.Id,
                section.Uuid,
                section.Name,
                section.StudentCount
            }).ToListAsync(cancellationToken);
        var policyValues = await (
            from assignment in dbContext.AcademicTermPolicyProfiles.AsNoTracking()
            join profile in dbContext.SchedulingPolicyProfiles.AsNoTracking()
                on new { assignment.SchoolId, ProfileId = assignment.PolicyProfileId }
                equals new { profile.SchoolId, ProfileId = profile.Id }
            where assignment.SchoolId == schoolId && assignment.AcademicTermId == term.Id
                && profile.IsActive && profile.ArchivedAt == null
            select profile).SingleOrDefaultAsync(cancellationToken);
        var policy = new Dictionary<string, object?>
        {
            ["optimization_preset"] = policyValues?.OptimizationPreset ?? "balanced",
            ["max_consecutive_periods"] = policyValues?.MaxConsecutivePeriods ?? (short)4,
            ["minimize_teacher_gaps_weight"] = policyValues?.MinimizeTeacherGapsWeight ?? (short)70,
            ["minimize_section_gaps_weight"] = policyValues?.MinimizeSectionGapsWeight ?? (short)70,
            ["distribute_subjects_weight"] = policyValues?.DistributeSubjectsWeight ?? (short)80,
            ["minimize_room_transfers_weight"] = policyValues?.MinimizeRoomTransfersWeight ?? (short)40,
            ["preferred_periods_weight"] = policyValues?.PreferredPeriodsWeight ?? (short)60,
            ["reduce_consecutive_weight"] = policyValues?.ReduceConsecutiveWeight ?? (short)60,
            ["designated_rooms_weight"] = policyValues?.DesignatedRoomsWeight ?? (short)50,
            ["balance_early_late_weight"] = policyValues?.BalanceEarlyLateWeight ?? (short)35,
            ["preserve_existing_weight"] = policyValues?.PreserveExistingWeight ?? (short)90
        };
        var lockedEntryValues = baselineVersionId.HasValue
            ? await dbContext.ScheduleEntries.AsNoTracking()
                .Where(item => item.SchoolId == schoolId
                    && item.ScheduleVersionId == baselineVersionId.Value && item.IsLocked
                    && item.ScheduleTimeSlotId.HasValue)
                .Select(item => new
                {
                    item.Uuid,
                    AssignmentUuid = item.TeachingAssignment.Uuid,
                    item.MeetingIndex,
                    TimeSlotUuid = item.ScheduleTimeSlot!.Uuid,
                    RoomUuid = item.Room.Uuid
                }).ToListAsync(cancellationToken)
            : [];
        var baselineEntryValues = baselineVersionId.HasValue
            ? await dbContext.ScheduleEntries.AsNoTracking()
                .Where(item => item.SchoolId == schoolId
                    && item.ScheduleVersionId == baselineVersionId.Value
                    && item.ScheduleTimeSlotId.HasValue)
                .Select(item => new
                {
                    AssignmentUuid = item.TeachingAssignment.Uuid,
                    item.MeetingIndex,
                    TimeSlotUuid = item.ScheduleTimeSlot!.Uuid,
                    RoomUuid = item.Room.Uuid
                }).ToListAsync(cancellationToken)
            : [];
        var lockedEntries = lockedEntryValues.Select(item => new Dictionary<string, object?>
        {
            ["uuid"] = item.Uuid,
            ["assignment_uuid"] = item.AssignmentUuid,
            ["meeting_index"] = item.MeetingIndex,
            ["time_slot_uuid"] = item.TimeSlotUuid,
            ["room_uuid"] = item.RoomUuid,
            ["is_locked"] = true,
            ["persisted_is_locked"] = true
        }).ToArray();
        var baselineEntries = baselineEntryValues.Select(item => new Dictionary<string, object?>
        {
            ["assignment_uuid"] = item.AssignmentUuid,
            ["meeting_index"] = item.MeetingIndex,
            ["time_slot_uuid"] = item.TimeSlotUuid,
            ["room_uuid"] = item.RoomUuid
        }).ToArray();
        var instructionalAvailability = slots.Select(slot => new
        {
            day = slot.DayOfWeek,
            start_minute = slot.StartsAtMinute,
            end_minute = slot.EndsAtMinute
        }).ToArray();
        var teacherSnapshots = teachers.Select(teacher => new
        {
            uuid = teacher.Uuid,
            display_name = FullName(teacher),
            qualified_subject_uuids = teacher.Specializations
                .Select(specialization => specialization.Subject.Uuid).Distinct().ToArray(),
            availability = teacherAvailability.Where(item => item.TeacherId == teacher.Id
                && item.AvailabilityType is "available" or "preferred").Select(item => new
                {
                    day = item.DayOfWeek,
                    start_minute = item.StartsAtMinute,
                    end_minute = item.EndsAtMinute
                }).ToArray(),
            preferred_availability = teacherAvailability.Where(item => item.TeacherId == teacher.Id
                && item.AvailabilityType == "preferred").Select(item => new
                {
                    day = item.DayOfWeek,
                    start_minute = item.StartsAtMinute,
                    end_minute = item.EndsAtMinute
                }).ToArray(),
            max_daily_minutes = teacher.MaxDailyMinutes,
            max_weekly_minutes = teacher.MaxWeeklyMinutes
        }).ToArray();
        var roomSnapshots = rooms.Select(room => new
        {
            uuid = room.Uuid,
            name = room.Name,
            room_type = room.RoomType,
            capacity = room.Capacity,
            availability = instructionalAvailability
        }).ToArray();
        var slotSnapshots = slots.Select(slot => new
        {
            uuid = slot.Uuid,
            shift_uuid = slot.Shift.Uuid,
            day = slot.DayOfWeek,
            start_minute = slot.StartsAtMinute,
            end_minute = slot.EndsAtMinute,
            is_instructional = true
        }).ToArray();
        var assignmentSnapshots = assignments.Select(assignment =>
        {
            var sectionIds = assignment.SectionId.HasValue
                ? [assignment.SectionId.Value]
                : groupMembers.Where(item => item.LearningGroupId == assignment.LearningGroupId)
                    .Select(item => item.Id).ToArray();
            var allowedSlotUuids = slots.Where(slot => sectionIds.Length > 0
                && sectionIds.All(sectionId => sectionShiftAssignments.Any(item =>
                    item.SectionId == sectionId && item.ShiftId == slot.ShiftId)))
                .Select(slot => slot.Uuid).ToArray();
            var memberSections = groupMembers.Where(item => item.LearningGroupId == assignment.LearningGroupId)
                .ToArray();
            var studentCount = assignment.Section?.StudentCount
                ?? memberSections.Sum(item => item.StudentCount);
            return new
            {
                uuid = assignment.Uuid,
                teacher_uuid = assignment.Teacher.Uuid,
                subject_uuid = assignment.Subject.Uuid,
                subject_code = assignment.Subject.Code,
                subject_name = assignment.Subject.Name,
                section_uuid = assignment.Section?.Uuid ?? assignment.LearningGroup?.Uuid ?? Guid.Empty,
                section_resource_uuids = assignment.Section is not null
                    ? new[] { assignment.Section.Uuid }
                    : memberSections.Select(item => item.Uuid).ToArray(),
                allowed_time_slot_uuids = allowedSlotUuids,
                section_name = assignment.Section?.Name ?? assignment.LearningGroup?.Name ?? string.Empty,
                student_count = studentCount,
                required_room_type = string.IsNullOrWhiteSpace(assignment.RequiredRoomType)
                    ? assignment.Subject.RequiredRoomType : assignment.RequiredRoomType,
                preferred_room_uuid = assignment.PreferredRoom?.Uuid,
                meetings_per_week = assignment.MeetingsPerWeek,
                meeting_duration_minutes = assignment.MeetingDurationMinutes,
                consecutive_periods = assignment.ConsecutivePeriods
            };
        }).ToArray();
        var snapshot = new
        {
            schema_version = 1,
            school_uuid = schoolUuid,
            school_year_uuid = schoolYearUuid,
            academic_term_uuid = term.Uuid,
            seed,
            time_limit_ms = timeLimitMs,
            policy,
            teachers = teacherSnapshots,
            rooms = roomSnapshots,
            time_slots = slotSnapshots,
            assignments = assignmentSnapshots,
            locked_entries = lockedEntries,
            baseline_entries = baselineEntries
        };
        return JsonSerializer.SerializeToElement(snapshot);
    }

    private async Task<ScopeIds> ResolveScopeAsync(long schoolId, long termId, EnqueueSchedulingJobRequest request, CancellationToken cancellationToken)
    {
        if (request.RegenerationScope == "full") return new(null, null, null);
        var teacher = request.RegenerationScope == "teacher" ? await dbContext.Teachers.SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == request.ScopeResourceUuid && item.IsActive && item.ArchivedAt == null, cancellationToken) : null;
        var section = request.RegenerationScope == "section" ? await dbContext.Sections.SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == request.ScopeResourceUuid && item.IsActive, cancellationToken) : null;
        if (teacher is null && section is null) throw new AppException("Scope resource was not found in this school.");
        return new(teacher?.Id, section?.Id, null);
    }

    private async Task<Access> RequireGenerateAccessAsync(AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var access = await dbContext.SchoolMemberships.Where(item => item.User.Uuid == user.UserId && item.Status == "active" && item.School.Uuid == schoolUuid && item.School.Status == "active" && item.MembershipRoles.Any(role => role.Role.Code == "school_administrator" || role.Role.Code == "school_scheduler" || role.Role.Code == "principal"))
            .Select(item => new Access(item.SchoolId, item.UserId)).SingleOrDefaultAsync(cancellationToken);
        return access ?? throw new AppException("You are not authorized to generate schedules for this school.", HttpStatusCode.Forbidden);
    }

    private async Task<long> RequireTermIdAsync(long schoolId, Guid termUuid, CancellationToken cancellationToken) => await dbContext.AcademicTerms.Where(item => item.SchoolId == schoolId && item.Uuid == termUuid && item.ArchivedAt == null).Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken) ?? throw new AppException("Academic term was not found in this school.");
    private static Guid? GetUuid(long? id, ScheduleVersion? version) => id.HasValue ? version?.Uuid : null;
    private Guid? GetScopeUuid(ScheduleGenerationJob job) => job.ScopeTeacherId.HasValue ? dbContext.Teachers.Where(item => item.Id == job.ScopeTeacherId.Value).Select(item => (Guid?)item.Uuid).FirstOrDefault() : job.ScopeSectionId.HasValue ? dbContext.Sections.Where(item => item.Id == job.ScopeSectionId.Value).Select(item => (Guid?)item.Uuid).FirstOrDefault() : null;
    private static JsonElement ParseJson(string? value) => JsonDocument.Parse(string.IsNullOrWhiteSpace(value) ? "{}" : value).RootElement.Clone();
    private static string FullName(ClassPilot.Api.Features.Teachers.Entities.Teacher teacher) => string.Join(' ', new[] { teacher.FirstName, teacher.MiddleName, teacher.LastName }.Where(value => !string.IsNullOrWhiteSpace(value)));
    private static DateTimeOffset ToDateTimeOffset(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    private static DateTimeOffset? ToNullableDateTimeOffset(DateTime? value) => value is null ? null : ToDateTimeOffset(value.Value);
    private static AppException NotFound(string message) => new(message, HttpStatusCode.NotFound);
    private sealed record Access(long SchoolId, long UserId);
    private sealed record ScopeIds(long? TeacherId, long? SectionId, long? LearningGroupId);
    private sealed record ResourcePlacement(string Kind, long Id, short DayOfWeek, short StartsAtMinute, short EndsAtMinute);
    private sealed record ValidatedGeneratedEntry(
        ClassPilot.Api.Features.SchedulingInputs.Entities.TeachingAssignment Assignment,
        ClassPilot.Api.Features.Rooms.Entities.Room Room,
        ScheduleTimeSlot FirstSlot,
        short MeetingIndex,
        short DayOfWeek,
        short StartsAtMinute,
        short EndsAtMinute,
        IReadOnlyList<long> SectionIds,
        bool IsLocked);
}
