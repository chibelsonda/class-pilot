using System.Net;
using System.Text.Json;
using ClassPilot.Api.Common.Data;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Schedules.Entities;
using ClassPilot.Api.Features.Schedules.Requests;
using ClassPilot.Api.Features.Schedules.Responses;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using ClassPilot.Api.Features.Notifications.Services;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Schedules.Services;

public sealed class SchedulesService(
    AppDbContext dbContext,
    TenantDbAccess tenant,
    NotificationsService notifications)
{
    public async Task<IReadOnlyList<ScheduleVersionResponse>> ListVersionsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        var termId = await RequireTermIdAsync(schoolId, academicTermUuid, cancellationToken);
        var versions = await dbContext.ScheduleVersions.AsNoTracking()
            .Where(version => version.SchoolId == schoolId && version.AcademicTermId == termId)
            .OrderByDescending(version => version.VersionNumber)
            .Select(version => new
            {
                version.Uuid,
                version.VersionNumber,
                version.Status,
                version.Revision,
                version.Seed,
                EntryCount = version.Entries.LongCount(),
                version.CreatedAt,
                version.PublishedAt
            })
            .ToListAsync(cancellationToken);
        return versions.Select(version => new ScheduleVersionResponse(
            version.Uuid,
            version.VersionNumber,
            version.Status,
            version.Revision,
            version.Seed,
            version.EntryCount,
            ToDateTimeOffset(version.CreatedAt),
            version.PublishedAt.HasValue ? ToDateTimeOffset(version.PublishedAt.Value) : null)).ToArray();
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

    private async Task<long> RequireTermIdAsync(
        long schoolId, Guid termUuid, CancellationToken cancellationToken) =>
        await dbContext.AcademicTerms
            .Where(term => term.SchoolId == schoolId && term.Uuid == termUuid && term.ArchivedAt == null)
            .Select(term => (long?)term.Id)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new AppException("Academic term was not found in this school.", HttpStatusCode.BadRequest);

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
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var version = await RequireEditableVersionAsync(
            schoolId, scheduleVersionUuid, request.ExpectedRevision, cancellationToken);
        var entry = await dbContext.ScheduleEntries
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Teacher)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Subject)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Section)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.LearningGroup)
            .Include(item => item.ScheduleTimeSlot)
            .Include(item => item.Room)
            .SingleOrDefaultAsync(item => item.SchoolId == schoolId
                && item.ScheduleVersionId == version.Id && item.Uuid == entryUuid, cancellationToken)
            ?? throw new AppException("Schedule entry was not found in this version.", HttpStatusCode.NotFound);
        if (entry.IsLocked)
            throw new AppException("Locked schedule entries cannot be moved.");
        var targetSlot = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .SingleOrDefaultAsync(slot => slot.SchoolId == schoolId
                && slot.AcademicTermId == version.AcademicTermId
                && slot.Uuid == request.TimeSlotUuid && slot.SlotType == "instructional"
                && slot.IsActive && slot.ArchivedAt == null, cancellationToken)
            ?? throw new AppException("Select an active instructional time slot.");
        var targetRoom = await dbContext.Rooms.AsNoTracking()
            .SingleOrDefaultAsync(room => room.SchoolId == schoolId && room.Uuid == request.RoomUuid
                && room.IsActive, cancellationToken)
            ?? throw new AppException("Select an active room.");
        var block = await RequireValidBlockAsync(version.AcademicTermId, targetSlot, entry.TeachingAssignment,
            cancellationToken);
        await ValidatePlacementAsync(version, entry, targetRoom, block, [entry.Id], cancellationToken);

        var beforeSlot = entry.ScheduleTimeSlot
            ?? throw new AppException("Schedule entry is missing its time slot.");
        var beforeState = SerializeStates([new EntryPlacement(entry.Uuid, beforeSlot.Uuid, entry.Room.Uuid)]);
        var afterState = SerializeStates([new EntryPlacement(entry.Uuid, targetSlot.Uuid, targetRoom.Uuid)]);
        var now = DateTime.UtcNow;
        await SupersedeRedoOperationsAsync(version.Id, now, cancellationToken);
        entry.RoomId = targetRoom.Id;
        entry.ScheduleTimeSlotId = targetSlot.Id;
        entry.DayOfWeek = block.DayOfWeek;
        entry.StartsAtMinute = block.StartsAtMinute;
        entry.EndsAtMinute = block.EndsAtMinute;
        entry.UpdatedAt = now;
        version.Revision++;
        version.UpdatedAt = now;
        var operation = new ScheduleEditOperation
        {
            SchoolId = schoolId,
            ScheduleVersionId = version.Id,
            ActorUserId = user.UserId,
            OperationType = "move",
            BeforeState = beforeState,
            AfterState = afterState,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.ScheduleEditOperations.Add(operation);
        AddRevisionEvent(version, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ScheduleEntryMutationResponse(entry.Uuid, version.Revision, operation.Uuid);
    }

    private async Task<ScheduleVersion> RequireEditableVersionAsync(
        long schoolId, Guid scheduleVersionUuid, int expectedRevision,
        CancellationToken cancellationToken)
    {
        var version = await dbContext.ScheduleVersions.SingleOrDefaultAsync(item =>
            item.SchoolId == schoolId && item.Uuid == scheduleVersionUuid, cancellationToken)
            ?? throw new AppException("Schedule version was not found in this school.", HttpStatusCode.NotFound);
        if (version.Revision != expectedRevision)
            throw new AppException("The schedule changed in another session; reload before editing.", HttpStatusCode.Conflict);
        if (version.Status is not ("draft" or "changes_requested"))
            throw new AppException("Only draft or changes-requested schedules can be edited.");
        return version;
    }

    private async Task<TimeBlock> RequireValidBlockAsync(
        long academicTermId, ScheduleTimeSlot firstSlot, TeachingAssignment assignment,
        CancellationToken cancellationToken)
    {
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(slot => slot.SchoolId == firstSlot.SchoolId
                && slot.AcademicTermId == academicTermId && slot.ShiftId == firstSlot.ShiftId
                && slot.DayOfWeek == firstSlot.DayOfWeek && slot.SlotType == "instructional"
                && slot.IsActive && slot.ArchivedAt == null
                && slot.StartsAtMinute >= firstSlot.StartsAtMinute)
            .OrderBy(slot => slot.StartsAtMinute)
            .Take(Math.Max(assignment.ConsecutivePeriods, (short)1))
            .ToListAsync(cancellationToken);
        var requiredPeriods = Math.Max(assignment.ConsecutivePeriods, (short)1);
        if (slots.Count != requiredPeriods
            || slots[0].StartsAtMinute != firstSlot.StartsAtMinute
            || slots[^1].EndsAtMinute - slots[0].StartsAtMinute != assignment.MeetingDurationMinutes
            || slots.Sum(slot => slot.EndsAtMinute - slot.StartsAtMinute)
                != assignment.MeetingDurationMinutes
            || slots.Zip(slots.Skip(1), (first, second) =>
                first.EndsAtMinute == second.StartsAtMinute).Any(value => !value))
        {
            throw new AppException("Time slot does not begin a valid consecutive block for the assignment.");
        }
        return new TimeBlock(firstSlot.DayOfWeek, slots[0].StartsAtMinute, slots[^1].EndsAtMinute,
            firstSlot.ShiftId);
    }

    private async Task ValidatePlacementAsync(
        ScheduleVersion version, ScheduleEntry entry, ClassPilot.Api.Features.Rooms.Entities.Room room,
        TimeBlock block, IReadOnlyCollection<long> excludedEntryIds, CancellationToken cancellationToken)
    {
        var assignment = entry.TeachingAssignment;
        var requiredRoomType = string.IsNullOrWhiteSpace(assignment.RequiredRoomType)
            ? assignment.Subject.RequiredRoomType : assignment.RequiredRoomType;
        var sectionIds = await GetSectionIdsAsync(assignment, cancellationToken);
        if (sectionIds.Count > 0)
        {
            var studentCount = await dbContext.Sections.AsNoTracking()
                .Where(section => sectionIds.Contains(section.Id))
                .SumAsync(section => section.StudentCount, cancellationToken);
            if (room.Capacity < studentCount)
                throw new AppException("Room capacity is insufficient.");
            var shiftCount = await dbContext.SectionShiftAssignments.AsNoTracking()
                .Where(item => item.AcademicTermId == version.AcademicTermId
                    && sectionIds.Contains(item.SectionId) && item.ShiftId == block.ShiftId)
                .Select(item => item.SectionId)
                .Distinct()
                .CountAsync(cancellationToken);
            if (shiftCount != sectionIds.Count)
                throw new AppException("Time slot is outside the section shift.");
        }
        if (!string.IsNullOrWhiteSpace(requiredRoomType)
            && !string.Equals(room.RoomType, requiredRoomType, StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException("Room type does not satisfy the assignment requirement.");
        }
        var available = await dbContext.TeacherAvailabilityWindows.AsNoTracking().AnyAsync(window =>
            window.SchoolId == version.SchoolId && window.AcademicTermId == version.AcademicTermId
            && window.TeacherId == assignment.TeacherId && window.DayOfWeek == block.DayOfWeek
            && (window.AvailabilityType == "available" || window.AvailabilityType == "preferred")
            && window.ArchivedAt == null && window.StartsAtMinute <= block.StartsAtMinute
            && window.EndsAtMinute >= block.EndsAtMinute, cancellationToken);
        if (!available)
            throw new AppException("Teacher is unavailable for this time slot.");

        var existingEntries = await dbContext.ScheduleEntries.AsNoTracking()
            .Include(item => item.TeachingAssignment)
            .Where(item => item.SchoolId == version.SchoolId
                && item.ScheduleVersionId == version.Id && !excludedEntryIds.Contains(item.Id))
            .ToListAsync(cancellationToken);
        var targetResources = sectionIds.ToHashSet();
        foreach (var existing in existingEntries.Where(item =>
            item.DayOfWeek == block.DayOfWeek
            && item.StartsAtMinute < block.EndsAtMinute
            && block.StartsAtMinute < item.EndsAtMinute))
        {
            var sameTeacher = existing.TeachingAssignment.TeacherId == assignment.TeacherId;
            var sameRoom = existing.RoomId == room.Id;
            var existingSections = await GetSectionIdsAsync(existing.TeachingAssignment, cancellationToken);
            var sameLearningGroup = assignment.LearningGroupId.HasValue
                && existing.TeachingAssignment.LearningGroupId == assignment.LearningGroupId;
            if (sameTeacher || sameRoom || sameLearningGroup
                || existingSections.Any(targetResources.Contains))
                throw new AppException("The move conflicts with an existing teacher, room, or section assignment.");
        }
    }

    private async Task<HashSet<long>> GetSectionIdsAsync(
        TeachingAssignment assignment, CancellationToken cancellationToken)
    {
        if (assignment.SectionId.HasValue) return [assignment.SectionId.Value];
        if (!assignment.LearningGroupId.HasValue) return [];
        return (await dbContext.LearningGroupSections.AsNoTracking()
            .Where(item => item.LearningGroupId == assignment.LearningGroupId.Value)
            .Select(item => item.SectionId)
            .ToListAsync(cancellationToken)).ToHashSet();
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

    private sealed record EntryPlacementResult(
        ScheduleEntry Entry,
        ScheduleTimeSlot Slot,
        ClassPilot.Api.Features.Rooms.Entities.Room Room,
        TimeBlock Block);

    private sealed record TimeBlock(short DayOfWeek, short StartsAtMinute, short EndsAtMinute, long ShiftId);

    public async Task<ScheduleSwapResponse> SwapEntriesAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid, Guid firstEntryUuid,
        SwapScheduleEntriesRequest request, CancellationToken cancellationToken)
    {
        if (firstEntryUuid == request.SecondEntryUuid)
            throw new AppException("Select two different schedule entries.");
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var version = await RequireEditableVersionAsync(
            schoolId, scheduleVersionUuid, request.ExpectedRevision, cancellationToken);
        var entries = await dbContext.ScheduleEntries
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Teacher)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Subject)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Section)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.LearningGroup)
            .Include(item => item.ScheduleTimeSlot)
            .Include(item => item.Room)
            .Where(item => item.SchoolId == schoolId && item.ScheduleVersionId == version.Id
                && (item.Uuid == firstEntryUuid || item.Uuid == request.SecondEntryUuid))
            .ToListAsync(cancellationToken);
        var first = entries.SingleOrDefault(item => item.Uuid == firstEntryUuid)
            ?? throw new AppException("One or both schedule entries were not found.", HttpStatusCode.NotFound);
        var second = entries.SingleOrDefault(item => item.Uuid == request.SecondEntryUuid)
            ?? throw new AppException("One or both schedule entries were not found.", HttpStatusCode.NotFound);
        if (first.IsLocked || second.IsLocked)
            throw new AppException("Locked schedule entries cannot be moved.");
        var firstSlot = first.ScheduleTimeSlot
            ?? throw new AppException("Schedule entry is missing its time slot.");
        var secondSlot = second.ScheduleTimeSlot
            ?? throw new AppException("Schedule entry is missing its time slot.");
        var firstTargetBlock = await RequireValidBlockAsync(
            version.AcademicTermId, secondSlot, first.TeachingAssignment, cancellationToken);
        var secondTargetBlock = await RequireValidBlockAsync(
            version.AcademicTermId, firstSlot, second.TeachingAssignment, cancellationToken);
        var excluded = new[] { first.Id, second.Id };
        await ValidatePlacementAsync(version, first, second.Room, firstTargetBlock, excluded, cancellationToken);
        await ValidatePlacementAsync(version, second, first.Room, secondTargetBlock, excluded, cancellationToken);

        var beforeState = SerializeStates([
            new EntryPlacement(first.Uuid, firstSlot.Uuid, first.Room.Uuid),
            new EntryPlacement(second.Uuid, secondSlot.Uuid, second.Room.Uuid)
        ]);
        var afterState = SerializeStates([
            new EntryPlacement(first.Uuid, secondSlot.Uuid, first.Room.Uuid),
            new EntryPlacement(second.Uuid, firstSlot.Uuid, second.Room.Uuid)
        ]);
        var now = DateTime.UtcNow;
        await SupersedeRedoOperationsAsync(version.Id, now, cancellationToken);
        ApplyPlacement(first, secondSlot, second.Room, firstTargetBlock, now);
        ApplyPlacement(second, firstSlot, first.Room, secondTargetBlock, now);
        version.Revision++;
        version.UpdatedAt = now;
        var operation = new ScheduleEditOperation
        {
            SchoolId = schoolId,
            ScheduleVersionId = version.Id,
            ActorUserId = user.UserId,
            OperationType = "swap",
            BeforeState = beforeState,
            AfterState = afterState,
            CreatedAt = now,
            UpdatedAt = now
        };
        dbContext.ScheduleEditOperations.Add(operation);
        AddRevisionEvent(version, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ScheduleSwapResponse(first.Uuid, second.Uuid, version.Revision, operation.Uuid);
    }

    private static void ApplyPlacement(
        ScheduleEntry entry, ScheduleTimeSlot slot,
        ClassPilot.Api.Features.Rooms.Entities.Room room, TimeBlock block, DateTime now)
    {
        entry.RoomId = room.Id;
        entry.ScheduleTimeSlotId = slot.Id;
        entry.DayOfWeek = block.DayOfWeek;
        entry.StartsAtMinute = block.StartsAtMinute;
        entry.EndsAtMinute = block.EndsAtMinute;
        entry.UpdatedAt = now;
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
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var version = await RequireEditableVersionAsync(
            schoolId, scheduleVersionUuid, request.ExpectedRevision, cancellationToken);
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
        var entries = await dbContext.ScheduleEntries
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Teacher)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Subject)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.Section)
            .Include(item => item.TeachingAssignment).ThenInclude(assignment => assignment.LearningGroup)
            .Include(item => item.ScheduleTimeSlot)
            .Include(item => item.Room)
            .Where(item => item.SchoolId == schoolId && item.ScheduleVersionId == version.Id
                && states.Select(state => state.EntryUuid).Contains(item.Uuid))
            .ToListAsync(cancellationToken);
        if (entries.Count != states.Count)
            throw new AppException("The schedule edit references an entry that no longer exists.");

        var excludedIds = entries.Select(item => item.Id).ToArray();
        var placements = new List<EntryPlacementResult>(states.Count);
        foreach (var state in states)
        {
            var entry = entries.Single(item => item.Uuid == state.EntryUuid);
            if (entry.IsLocked)
                throw new AppException("Locked schedule entries cannot be moved.");
            var slot = await dbContext.ScheduleTimeSlots.AsNoTracking()
                .SingleOrDefaultAsync(item => item.SchoolId == schoolId
                    && item.AcademicTermId == version.AcademicTermId && item.Uuid == state.TimeSlotUuid
                    && item.SlotType == "instructional" && item.IsActive && item.ArchivedAt == null,
                    cancellationToken)
                ?? throw new AppException("The schedule edit references an invalid time slot.");
            var room = await dbContext.Rooms.AsNoTracking()
                .SingleOrDefaultAsync(item => item.SchoolId == schoolId && item.Uuid == state.RoomUuid
                    && item.IsActive, cancellationToken)
                ?? throw new AppException("The schedule edit references an invalid room.");
            var block = await RequireValidBlockAsync(
                version.AcademicTermId, slot, entry.TeachingAssignment, cancellationToken);
            await ValidatePlacementAsync(version, entry, room, block, excludedIds, cancellationToken);
            placements.Add(new EntryPlacementResult(entry, slot, room, block));
        }

        var now = DateTime.UtcNow;
        foreach (var placement in placements)
            ApplyPlacement(placement.Entry, placement.Slot, placement.Room, placement.Block, now);
        operation.IsApplied = direction == "redo";
        if (direction == "undo") operation.UndoneAt = now;
        else operation.RedoneAt = now;
        operation.UpdatedAt = now;
        version.Revision++;
        version.UpdatedAt = now;
        AddRevisionEvent(version, now);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ScheduleRestoreResponse(operation.Uuid, operation.OperationType,
            version.Revision, direction);
    }

    public async Task<ScheduleWorkflowResponse> TransitionAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid scheduleVersionUuid,
        TransitionScheduleVersionRequest request, CancellationToken cancellationToken)
    {
        var schoolId = await tenant.RequireSchoolIdAsync(user, schoolUuid, cancellationToken);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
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

        var (newStatus, reviewAction) = ResolveTransition(version.Status, request);
        var now = DateTime.UtcNow;
        if (request.Action == "publish")
        {
            var previousPublished = await dbContext.ScheduleVersions
                .Where(item => item.AcademicTermId == version.AcademicTermId
                    && item.Status == "published" && item.Id != version.Id)
                .ToListAsync(cancellationToken);
            foreach (var previous in previousPublished)
            {
                previous.Status = "archived";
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
