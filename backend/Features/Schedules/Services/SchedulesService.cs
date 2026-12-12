using System.Net;
using System.Text.Json;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.Schedules.Requests;
using ClassPilot.Api.Features.Schedules.Responses;
using ClassPilot.Api.Features.SchedulingJobs.Services;
using ClassPilot.Api.Features.SchedulingJobs.Worker;
using ClassPilot.Api.Features.Schools.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using ClassPilot.Api.Features.Notifications.Services;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Schedules.Services;

public sealed class SchedulesService(
    AppDbContext dbContext,
    TenantDbAccess tenant,
    NotificationsService notifications,
    SchedulingRevisions revisions,
    SchedulingSnapshotBuilder snapshots)
{
    public async Task<IReadOnlyList<ScheduleVersionResponse>> ListVersionsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var term = await dbContext.AcademicTerms.AsNoTracking().SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == academicTermUuid && item.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Academic term was not found in this school.", HttpStatusCode.NotFound);
        var versions = await dbContext.ScheduleVersions.AsNoTracking()
            .Where(version => version.SchoolId == schoolId && version.AcademicTermId == term.Id)
            .OrderByDescending(version => version.VersionNumber)
            .Select(version => new
            {
                version.Uuid,
                version.VersionNumber,
                version.Status,
                version.Revision,
                version.InputRevision,
                version.Seed,
                EntryCount = version.Entries.LongCount(),
                version.CreatedAt,
                version.PublishedAt
            })
            .ToListAsync(cancellationToken);
        return versions.Select(version =>
        {
            var requiresCurrentInputs = version.Status is not ("published" or "archived");
            return new ScheduleVersionResponse(
                version.Uuid,
                version.VersionNumber,
                version.Status,
                version.Revision,
                version.Seed,
                version.EntryCount,
                ToDateTimeOffset(version.CreatedAt),
                version.PublishedAt.HasValue ? ToDateTimeOffset(version.PublishedAt.Value) : null,
                InputsStale: requiresCurrentInputs && version.InputRevision != term.SchedulingInputRevision,
                InputsUnverified: requiresCurrentInputs && version.InputRevision is null);
        }).ToArray();
    }

    public async Task<IReadOnlyList<ScheduleEntryResponse>> ListEntriesAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var entries = await dbContext.ScheduleEntries.AsNoTracking()
            .Include(entry => entry.TeachingAssignment).ThenInclude(assignment => assignment.Teacher)
            .Include(entry => entry.TeachingAssignment).ThenInclude(assignment => assignment.Subject)
            .Include(entry => entry.TeachingAssignment).ThenInclude(assignment => assignment.Section)
            .Include(entry => entry.TeachingAssignment).ThenInclude(assignment => assignment.LearningGroup)
            .Include(entry => entry.Room)
            .Include(entry => entry.ScheduleTimeSlot)
            .Where(entry => entry.SchoolId == schoolId
                && entry.ScheduleVersion.Uuid == scheduleVersionUuid)
            .ToListAsync(cancellationToken);
        if (entries.Count == 0 && !await dbContext.ScheduleVersions.AnyAsync(version =>
            version.SchoolId == schoolId && version.Uuid == scheduleVersionUuid, cancellationToken))
        {
            throw new AppException("Schedule version was not found in this school.", HttpStatusCode.NotFound);
        }
        return entries
            .OrderBy(entry => entry.DayOfWeek)
            .ThenBy(entry => entry.StartsAtMinute)
            .ThenBy(entry => entry.TeachingAssignment.Section?.Name
                ?? entry.TeachingAssignment.LearningGroup?.Name)
            .ThenBy(entry => entry.TeachingAssignment.Subject.Name)
            .Select(entry => ToEntryResponse(entry))
            .ToArray();
    }

    public async Task<ScheduleEntryEditOptionsResponse> GetEditOptionsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid, Guid entryUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var version = await dbContext.ScheduleVersions.AsNoTracking().SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == scheduleVersionUuid, cancellationToken)
            ?? throw new AppException("Schedule version was not found in this school.", HttpStatusCode.NotFound);
        var entryExists = await dbContext.ScheduleEntries.AnyAsync(entry =>
            entry.SchoolId == schoolId && entry.ScheduleVersionId == version.Id && entry.Uuid == entryUuid,
            cancellationToken);
        if (!entryExists)
        {
            throw new AppException("Schedule entry was not found in this version.", HttpStatusCode.NotFound);
        }
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(slot => slot.SchoolId == schoolId && slot.AcademicTermId == version.AcademicTermId
                && slot.IsActive && slot.ArchivedAt == null && slot.SlotType == "instructional")
            .OrderBy(slot => slot.DayOfWeek).ThenBy(slot => slot.StartsAtMinute)
            .Select(slot => new ScheduleTimeSlotOption(
                slot.Uuid, slot.DayOfWeek, slot.StartsAtMinute, slot.EndsAtMinute, slot.Label))
            .ToListAsync(cancellationToken);
        var rooms = await dbContext.Rooms.AsNoTracking()
            .Where(room => room.SchoolId == schoolId && room.IsActive)
            .OrderBy(room => room.Code)
            .Select(room => new ScheduleRoomOption(
                room.Uuid, room.Name, room.Code, room.RoomType, room.Capacity))
            .ToListAsync(cancellationToken);
        return new ScheduleEntryEditOptionsResponse(slots, rooms);
    }

    public async Task<ScheduleEditHistoryResponse> GetEditHistoryAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var versionId = await dbContext.ScheduleVersions
            .Where(version => version.SchoolId == schoolId && version.Uuid == scheduleVersionUuid)
            .Select(version => (long?)version.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Schedule version was not found in this school.", HttpStatusCode.NotFound);

        var operations = await dbContext.ScheduleEditOperations.AsNoTracking()
            .Where(operation => operation.SchoolId == schoolId
                && operation.ScheduleVersionId == versionId)
            .OrderByDescending(operation => operation.Id)
            .Take(25)
            .ToListAsync(cancellationToken);
        var actorIds = operations.Select(operation => operation.ActorUserId).Distinct().ToArray();
        var actors = await dbContext.Users.AsNoTracking()
            .Where(actor => actorIds.Contains(actor.Uuid))
            .ToDictionaryAsync(actor => actor.Uuid, actor => actor.DisplayName, cancellationToken);

        var canUndo = operations.Any(operation => operation.IsApplied && operation.SupersededAt == null);
        var canRedo = operations.Any(operation => !operation.IsApplied && operation.SupersededAt == null);
        var responses = operations.Select(operation => new ScheduleEditOperationResponse(
            operation.Uuid,
            operation.OperationType,
            CountStateEntries(operation.BeforeState),
            operation.IsApplied,
            operation.SupersededAt.HasValue,
            actors.GetValueOrDefault(operation.ActorUserId, "Unknown user"),
            ToDateTimeOffset(operation.CreatedAt))).ToArray();

        return new ScheduleEditHistoryResponse(canUndo, canRedo, responses);
    }

    public async Task<IReadOnlyList<ScheduleReviewResponse>> ListReviewsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid,
        CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var versionId = await dbContext.ScheduleVersions
            .Where(version => version.SchoolId == schoolId && version.Uuid == scheduleVersionUuid)
            .Select(version => (long?)version.Id)
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Schedule version was not found in this school.", HttpStatusCode.NotFound);
        var reviews = await (
            from review in dbContext.ScheduleReviews.AsNoTracking()
            join reviewer in dbContext.Users.AsNoTracking()
                on review.ReviewerUserId equals reviewer.Uuid
            where review.SchoolId == schoolId && review.ScheduleVersionId == versionId
            orderby review.CreatedAt
            select new
            {
                review.Uuid,
                review.Action,
                review.Comment,
                ReviewerDisplayName = reviewer.DisplayName,
                review.CreatedAt
            }).ToListAsync(cancellationToken);
        return reviews.Select(review => new ScheduleReviewResponse(
            review.Uuid, review.Action, review.Comment, review.ReviewerDisplayName,
            ToDateTimeOffset(review.CreatedAt))).ToArray();
    }

    private static ScheduleEntryResponse ToEntryResponse(ScheduleEntry entry)
    {
        var slot = entry.ScheduleTimeSlot
            ?? throw new InvalidOperationException("Schedule entry is missing its time slot.");
        var assignment = entry.TeachingAssignment;
        var targetUuid = assignment.Section?.Uuid ?? assignment.LearningGroup?.Uuid
            ?? throw new InvalidOperationException("Schedule assignment is missing its target.");
        var targetName = assignment.Section?.Name ?? assignment.LearningGroup?.Name
            ?? throw new InvalidOperationException("Schedule assignment is missing its target.");
        return new ScheduleEntryResponse(
            entry.Uuid,
            assignment.Uuid,
            entry.MeetingIndex,
            assignment.Teacher.Uuid,
            FullName(assignment.Teacher),
            assignment.Subject.Uuid,
            assignment.Subject.Code,
            assignment.Subject.Name,
            targetUuid,
            targetName,
            entry.Room.Uuid,
            entry.Room.Name,
            slot.Uuid,
            entry.DayOfWeek,
            entry.StartsAtMinute,
            entry.EndsAtMinute,
            entry.IsLocked);
    }

    private static string FullName(Teacher teacher) =>
        string.Join(' ', new[] { teacher.FirstName, teacher.MiddleName, teacher.LastName }
            .Where(value => !string.IsNullOrWhiteSpace(value)));

    private static DateTimeOffset ToDateTimeOffset(DateTime value) =>
        new(value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value);

    public async Task<ScheduleEntryMutationResponse> UpdateEntryAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid, Guid entryUuid,
        UpdateScheduleEntryRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockVersionTermAsync(schoolId, scheduleVersionUuid, cancellationToken);
        var version = await RequireEditableVersionAsync(term, scheduleVersionUuid, request.ExpectedRevision, cancellationToken);
        var entries = await LoadEditableEntriesAsync(version, cancellationToken);
        var entry = RequireEntry(entries, entryUuid);
        var before = ToPlacement(entry);
        var after = new EntryPlacement(entry.Uuid, request.TimeSlotUuid, request.RoomUuid);
        var now = DateTime.UtcNow;
        await ApplyEditAsync(term, version, entries, [after], now, cancellationToken);
        var operation = await RecordOperationAsync(version, user.UserId, "move", [before], [after], now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(entry.Uuid, version.Revision, operation.Uuid);
    }

    private async Task<ScheduleVersion> RequireEditableVersionAsync(
        AcademicTerm term, Guid scheduleVersionUuid, int expectedRevision, CancellationToken cancellationToken)
    {
        var version = await RequireDraftAsync(term, scheduleVersionUuid, expectedRevision, cancellationToken);
        SchedulingRevisions.RequireCurrent(term, version.InputRevision);
        return version;
    }

    private async Task<ScheduleVersion> RequireDraftAsync(
        AcademicTerm term, Guid scheduleVersionUuid, int expectedRevision, CancellationToken cancellationToken)
    {
        var version = await dbContext.ScheduleVersions.SingleAsync(item =>
            item.SchoolId == term.SchoolId && item.AcademicTermId == term.Id && item.Uuid == scheduleVersionUuid, cancellationToken);
        if (version.Revision != expectedRevision)
            throw new AppException("The schedule changed in another session; reload before editing.", HttpStatusCode.Conflict);
        if (version.Status is not ("draft" or "changes_requested"))
            throw new AppException("Only draft or changes-requested schedules can be edited.");
        return version;
    }

    public async Task<ScheduleWorkflowResponse> ValidateDraftAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid,
        ValidateScheduleDraftRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockVersionTermAsync(schoolId, scheduleVersionUuid, cancellationToken);
        var version = await RequireDraftAsync(term, scheduleVersionUuid, request.ExpectedRevision, cancellationToken);
        if (version.InputRevision.HasValue)
        {
            SchedulingRevisions.RequireCurrent(term, version.InputRevision);
            return new(version.Uuid, version.Status, version.Revision, null);
        }

        var entries = (await LoadEditableEntriesAsync(version, cancellationToken)).Values
            .ToDictionary(entry => (entry.TeachingAssignment.Uuid, (int)entry.MeetingIndex));
        var placements = entries.Values.Select(entry => new SchedulingResultValidator.Placement(
            entry.TeachingAssignment.Uuid, entry.MeetingIndex, entry.Room.Uuid,
            ToPlacement(entry).TimeSlotUuid, entry.IsLocked, SlotBlock: null)).ToArray();
        var validated = await ValidatePlacementsAsync(term, version, placements, cancellationToken);
        foreach (var placement in validated)
        {
            var saved = entries[(placement.Request.AssignmentUuid, placement.Request.MeetingIndex)];
            var current = placement.Candidate;
            if (saved.DayOfWeek != current.Day || saved.StartsAtMinute != current.StartMinute
                || saved.EndsAtMinute != current.EndMinute)
            {
                throw new AppException("A saved meeting no longer matches its time slot. Generate a current draft.",
                    HttpStatusCode.Conflict);
            }
        }

        // A draft's assignments may have changed since its bookings were last written.
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            SELECT app.refresh_schedule_bookings(entry)
            FROM app.schedule_entries entry
            WHERE entry.school_id = {schoolId} AND entry.schedule_version_id = {version.Id}
            """, cancellationToken);
        var now = DateTime.UtcNow;
        version.InputRevision = term.SchedulingInputRevision;
        version.Revision++;
        version.UpdatedAt = now;
        AddRevisionEvent(version, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(version.Uuid, version.Status, version.Revision, null);
    }

    private async Task<Dictionary<Guid, ScheduleEntry>> LoadEditableEntriesAsync(
        ScheduleVersion version, CancellationToken cancellationToken) =>
        await dbContext.ScheduleEntries
            .Include(entry => entry.TeachingAssignment)
            .Include(entry => entry.ScheduleTimeSlot).Include(entry => entry.Room)
            .Where(entry => entry.SchoolId == version.SchoolId && entry.ScheduleVersionId == version.Id)
            .ToDictionaryAsync(entry => entry.Uuid, cancellationToken);

    private static ScheduleEntry RequireEntry(IReadOnlyDictionary<Guid, ScheduleEntry> entries, Guid uuid) =>
        entries.GetValueOrDefault(uuid) ?? throw new AppException(
            "Schedule entry was not found in this version.", HttpStatusCode.NotFound);

    private static EntryPlacement ToPlacement(ScheduleEntry entry) => new(
        entry.Uuid, entry.ScheduleTimeSlot?.Uuid ?? throw new AppException("Schedule entry is missing its time slot."),
        entry.Room.Uuid);

    private async Task ApplyEditAsync(
        AcademicTerm term, ScheduleVersion version, IReadOnlyDictionary<Guid, ScheduleEntry> entries,
        IReadOnlyList<EntryPlacement> proposed, DateTime now, CancellationToken cancellationToken)
    {
        foreach (var placement in proposed)
        {
            if (RequireEntry(entries, placement.EntryUuid).IsLocked)
                throw new AppException("Locked schedule entries cannot be moved.");
        }
        var changes = proposed.ToDictionary(item => item.EntryUuid);
        var finalPlacements = entries.Values.Select(entry =>
        {
            var placement = changes.GetValueOrDefault(entry.Uuid) ?? ToPlacement(entry);
            return new SchedulingResultValidator.Placement(entry.TeachingAssignment.Uuid, entry.MeetingIndex,
                placement.RoomUuid, placement.TimeSlotUuid, entry.IsLocked, SlotBlock: null);
        }).ToArray();
        var validated = await ValidatePlacementsAsync(term, version, finalPlacements, cancellationToken);
        var byMeeting = validated.ToDictionary(item => (item.Request.AssignmentUuid, item.Request.MeetingIndex));
        var targetRooms = proposed.Select(item => item.RoomUuid).Distinct().ToArray();
        var roomIds = await dbContext.Rooms.AsNoTracking().Where(item =>
            item.SchoolId == version.SchoolId && targetRooms.Contains(item.Uuid))
            .ToDictionaryAsync(item => item.Uuid, item => item.Id, cancellationToken);
        var targetSlots = proposed.Select(item => item.TimeSlotUuid).Distinct().ToArray();
        var slotIds = await dbContext.ScheduleTimeSlots.AsNoTracking().Where(item =>
            item.SchoolId == version.SchoolId && item.AcademicTermId == term.Id && targetSlots.Contains(item.Uuid))
            .ToDictionaryAsync(item => item.Uuid, item => item.Id, cancellationToken);
        foreach (var placement in proposed)
        {
            var entry = entries[placement.EntryUuid];
            var candidate = byMeeting[(entry.TeachingAssignment.Uuid, entry.MeetingIndex)].Candidate;
            entry.RoomId = roomIds[placement.RoomUuid];
            entry.ScheduleTimeSlotId = slotIds[placement.TimeSlotUuid];
            entry.DayOfWeek = checked((short)candidate.Day);
            entry.StartsAtMinute = checked((short)candidate.StartMinute);
            entry.EndsAtMinute = checked((short)candidate.EndMinute);
            entry.UpdatedAt = now;
        }
        version.Revision++;
        version.UpdatedAt = now;
        AddRevisionEvent(version, now);
    }

    private async Task<IReadOnlyList<SchedulingResultValidator.ValidatedPlacement>> ValidatePlacementsAsync(
        AcademicTerm term, ScheduleVersion version, IReadOnlyCollection<SchedulingResultValidator.Placement> placements,
        CancellationToken cancellationToken)
    {
        var problem = await snapshots.BuildAsync(term.SchoolId, term, version.Seed ?? 0, 15_000,
            cancellationToken, version.Id);
        try
        {
            return SchedulingResultValidator.Validate(problem, placements, requireComplete: true);
        }
        catch (SchedulingContractException exception)
        {
            throw new AppException(exception.Message);
        }
    }

    private async Task<ScheduleEditOperation> RecordOperationAsync(
        ScheduleVersion version, Guid actorUuid, string kind, IReadOnlyList<EntryPlacement> before,
        IReadOnlyList<EntryPlacement> after, DateTime now, CancellationToken cancellationToken)
    {
        await SupersedeRedoOperationsAsync(version.Id, now, cancellationToken);
        var operation = new ScheduleEditOperation
        {
            SchoolId = version.SchoolId, ScheduleVersionId = version.Id, ActorUserId = actorUuid,
            OperationType = kind, BeforeState = SerializeStates(before), AfterState = SerializeStates(after),
            CreatedAt = now, UpdatedAt = now
        };
        dbContext.ScheduleEditOperations.Add(operation);
        await dbContext.SaveChangesAsync(cancellationToken);
        return operation;
    }

    private async Task SupersedeRedoOperationsAsync(
        long versionId, DateTime now, CancellationToken cancellationToken)
    {
        var redoOperations = await dbContext.ScheduleEditOperations
            .Where(operation => operation.ScheduleVersionId == versionId
                && !operation.IsApplied && operation.SupersededAt == null)
            .ToListAsync(cancellationToken);
        foreach (var operation in redoOperations)
        {
            operation.SupersededAt = now;
            operation.UpdatedAt = now;
        }
    }

    private void AddRevisionEvent(ScheduleVersion version, DateTime now) =>
        dbContext.ScheduleChangeEvents.Add(new ScheduleChangeEvent
        {
            SchoolId = version.SchoolId,
            ScheduleVersionId = version.Id,
            ScheduleVersionUuid = version.Uuid,
            Revision = version.Revision,
            Status = version.Status,
            EventType = "revised",
            CreatedAt = now
        });

    private static string SerializeStates(IReadOnlyList<EntryPlacement> states) =>
        JsonSerializer.Serialize(states.Select(state => new
        {
            entry_uuid = state.EntryUuid,
            time_slot_uuid = state.TimeSlotUuid,
            room_uuid = state.RoomUuid
        }));

    private sealed record EntryPlacement(Guid EntryUuid, Guid TimeSlotUuid, Guid RoomUuid);

    public async Task<ScheduleSwapResponse> SwapEntriesAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid, Guid firstEntryUuid,
        SwapScheduleEntriesRequest request, CancellationToken cancellationToken)
    {
        if (firstEntryUuid == request.SecondEntryUuid)
            throw new AppException("Select two different schedule entries.");
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockVersionTermAsync(schoolId, scheduleVersionUuid, cancellationToken);
        var version = await RequireEditableVersionAsync(term, scheduleVersionUuid, request.ExpectedRevision, cancellationToken);
        var entries = await LoadEditableEntriesAsync(version, cancellationToken);
        var first = ToPlacement(RequireEntry(entries, firstEntryUuid));
        var second = ToPlacement(RequireEntry(entries, request.SecondEntryUuid));
        EntryPlacement[] after = [second with { EntryUuid = firstEntryUuid }, first with { EntryUuid = request.SecondEntryUuid }];
        var now = DateTime.UtcNow;
        await ApplyEditAsync(term, version, entries, after, now, cancellationToken);
        var operation = await RecordOperationAsync(version, user.UserId, "swap", [first, second], after, now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(firstEntryUuid, request.SecondEntryUuid, version.Revision, operation.Uuid);
    }

    private static IReadOnlyList<EntryPlacement> DeserializeStates(string state)
    {
        using var document = JsonDocument.Parse(state);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new AppException("The schedule edit state is invalid.");
        return document.RootElement.EnumerateArray().Select(item => new EntryPlacement(
            item.GetProperty("entry_uuid").GetGuid(),
            item.GetProperty("time_slot_uuid").GetGuid(),
            item.GetProperty("room_uuid").GetGuid())).ToArray();
    }

    public async Task<ScheduleRestoreResponse> RestoreEditAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid, string direction,
        RestoreScheduleEditRequest request, CancellationToken cancellationToken)
    {
        if (direction is not ("undo" or "redo"))
            throw new AppException("Direction must be undo or redo.");
        var schoolId = await tenant.RequireSchedulingEditorAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockVersionTermAsync(schoolId, scheduleVersionUuid, cancellationToken);
        var version = await RequireEditableVersionAsync(term, scheduleVersionUuid, request.ExpectedRevision, cancellationToken);
        var operationQuery = dbContext.ScheduleEditOperations.Where(operation =>
            operation.SchoolId == schoolId && operation.ScheduleVersionId == version.Id
            && operation.SupersededAt == null);
        var operation = direction == "undo"
            ? await operationQuery.Where(item => item.IsApplied)
                .OrderByDescending(item => item.Id).FirstOrDefaultAsync(cancellationToken)
            : await operationQuery.Where(item => !item.IsApplied)
                .OrderBy(item => item.Id).FirstOrDefaultAsync(cancellationToken);
        if (operation is null)
            throw new AppException($"Nothing to {direction}.");

        var states = DeserializeStates(direction == "undo"
            ? operation.BeforeState : operation.AfterState);
        var entries = await LoadEditableEntriesAsync(version, cancellationToken);
        var now = DateTime.UtcNow;
        await ApplyEditAsync(term, version, entries, states, now, cancellationToken);
        operation.IsApplied = direction == "redo";
        if (direction == "undo") operation.UndoneAt = now;
        else operation.RedoneAt = now;
        operation.UpdatedAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ScheduleRestoreResponse(operation.Uuid, operation.OperationType,
            version.Revision, direction);
    }

    public async Task<ScheduleWorkflowResponse> TransitionAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid,
        TransitionScheduleVersionRequest request, CancellationToken cancellationToken)
    {
        var roles = request.Action == "submit_review"
            ? TenantDbAccess.SchedulingEditors
            : TenantDbAccess.ScheduleReviewers;
        var (schoolId, _) = await tenant.RequireMembershipAsync(user, schoolUuid, roles, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var term = await revisions.LockVersionTermAsync(schoolId, scheduleVersionUuid, cancellationToken);
        var version = await dbContext.ScheduleVersions
            .SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == scheduleVersionUuid,
                cancellationToken)
            ?? throw new AppException("Schedule version was not found in this school.", HttpStatusCode.NotFound);

        if (version.Revision != request.ExpectedRevision)
        {
            throw new AppException(
                "The schedule changed in another session; reload before continuing.",
                HttpStatusCode.Conflict);
        }

        if (request.Action != "request_changes")
            SchedulingRevisions.RequireCurrent(term, version.InputRevision);
        var (newStatus, reviewAction) = ResolveTransition(version.Status, request);
        var now = DateTime.UtcNow;
        if (request.Action == "publish")
        {
            var previousPublished = await dbContext.ScheduleVersions
                .Where(item => item.SchoolId == schoolId && item.AcademicTermId == version.AcademicTermId
                    && item.Status == "published" && item.Id != version.Id)
                .ToListAsync(cancellationToken);
            foreach (var previous in previousPublished)
            {
                previous.Status = "archived";
                previous.Revision++;
                previous.UpdatedAt = now;
                dbContext.ScheduleChangeEvents.Add(new ScheduleChangeEvent
                {
                    SchoolId = previous.SchoolId,
                    ScheduleVersionId = previous.Id,
                    ScheduleVersionUuid = previous.Uuid,
                    Revision = previous.Revision,
                    Status = previous.Status,
                    EventType = "status_changed",
                    CreatedAt = now
                });
            }

            version.PublishedAt = now;
        }

        version.Status = newStatus;
        version.Revision++;
        version.UpdatedAt = now;
        var review = new ScheduleReview
        {
            SchoolId = schoolId,
            ScheduleVersionId = version.Id,
            ReviewerUserId = user.UserId,
            Action = reviewAction,
            Comment = string.IsNullOrWhiteSpace(request.Comment) ? null : request.Comment.Trim(),
            CreatedAt = now
        };
        dbContext.ScheduleReviews.Add(review);
        dbContext.ScheduleChangeEvents.Add(new ScheduleChangeEvent
        {
            SchoolId = schoolId,
            ScheduleVersionId = version.Id,
            ScheduleVersionUuid = version.Uuid,
            Revision = version.Revision,
            Status = version.Status,
            EventType = "status_changed",
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await notifications.CreateScheduleReviewNotificationsAsync(review, version, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ScheduleWorkflowResponse(
            version.Uuid,
            version.Status,
            version.Revision,
            version.PublishedAt.HasValue ? ToDateTimeOffset(version.PublishedAt.Value) : null);
    }

    private static (string NewStatus, string ReviewAction) ResolveTransition(
        string currentStatus, TransitionScheduleVersionRequest request)
    {
        var transition = (request.Action, currentStatus) switch
        {
            ("submit_review", "draft") or ("submit_review", "changes_requested")
                => ("under_review", "submitted"),
            ("approve", "under_review") => ("approved", "approved"),
            ("request_changes", "under_review") when !string.IsNullOrWhiteSpace(request.Comment)
                => ("changes_requested", "changes_requested"),
            ("publish", "approved") => ("published", "published"),
            ("request_changes", "under_review")
                => throw new AppException("A change request requires a comment."),
            _ => throw new AppException(
                $"The schedule cannot perform '{request.Action}' while it is '{currentStatus}'.")
        };
        return transition;
    }

    private static int CountStateEntries(string state)
    {
        using var document = JsonDocument.Parse(state);
        return document.RootElement.ValueKind == JsonValueKind.Array
            ? document.RootElement.GetArrayLength()
            : 0;
    }

}
