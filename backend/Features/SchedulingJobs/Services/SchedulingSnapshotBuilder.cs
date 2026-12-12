using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.SchedulingInputs.Entities;
using ClassPilot.Api.Features.SchedulingJobs.Worker;
using ClassPilot.Api.Features.Schools.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingJobs.Services;

public sealed class SchedulingSnapshotBuilder(AppDbContext dbContext)
{
    public async Task<SchedulingProblem> BuildAsync(
        long schoolId,
        AcademicTerm term,
        int seed,
        int timeLimitMs,
        CancellationToken cancellationToken,
        long? baselineVersionId = null,
        string scope = "full",
        Guid? scopeUuid = null)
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
            .Include(item => item.Teacher)
            .Include(item => item.Subject)
            .Include(item => item.Section)
            .Include(item => item.LearningGroup)
            .Include(item => item.PreferredRoom)
            .ToListAsync(cancellationToken);
        var teacherIds = assignments.Select(item => item.TeacherId).Distinct().ToArray();
        var teachers = await dbContext.Teachers.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && teacherIds.Contains(item.Id) && item.IsActive && item.ArchivedAt == null)
            .Include(item => item.Specializations).ThenInclude(item => item.Subject)
            .OrderBy(item => item.LastName).ThenBy(item => item.FirstName)
            .ToListAsync(cancellationToken);
        var teacherAvailability = await dbContext.TeacherAvailabilityWindows.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && teacherIds.Contains(item.TeacherId) && item.ArchivedAt == null)
            .OrderBy(item => item.DayOfWeek).ThenBy(item => item.StartsAtMinute)
            .ToListAsync(cancellationToken);
        var rooms = await dbContext.Rooms.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.IsActive)
            .OrderBy(item => item.Code)
            .ToListAsync(cancellationToken);
        var slots = await dbContext.ScheduleTimeSlots.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.AcademicTermId == term.Id
                && item.IsActive && item.ArchivedAt == null && item.SlotType == "instructional"
                && item.Shift.IsActive && item.Shift.ArchivedAt == null)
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
                section.IsActive,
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
        var teacherWindows = teacherAvailability.ToLookup(window => window.TeacherId);
        var assignedShifts = sectionShiftAssignments.ToDictionary(item => item.SectionId, item => item.ShiftId);
        var sectionsByGroup = groupMembers.ToLookup(item => item.LearningGroupId);
        var instructionalAvailability = slots.Select(slot => new AvailabilityWindow
        {
            Day = slot.DayOfWeek,
            StartMinute = slot.StartsAtMinute,
            EndMinute = slot.EndsAtMinute
        }).ToList();
        var roomIds = rooms.Select(room => room.Id).ToHashSet();
        var assignmentSnapshots = assignments.Select(assignment =>
        {
            var memberSections = sectionsByGroup[assignment.LearningGroupId.GetValueOrDefault()].ToArray();
            var sectionIds = assignment.SectionId is long sectionId
                ? [sectionId] : memberSections.Select(item => item.Id).ToArray();
            var targetActive = assignment.Section?.IsActive == true
                || (assignment.LearningGroup is { IsActive: true, ArchivedAt: null } && memberSections.All(item => item.IsActive));
            var allowedSlots = slots.Where(slot => targetActive && sectionIds.Length > 0
                && sectionIds.All(id => assignedShifts.GetValueOrDefault(id) == slot.ShiftId));
            return new AssignmentSnapshot
            {
                Uuid = assignment.Uuid,
                TeacherUuid = assignment.Teacher.Uuid,
                SubjectUuid = assignment.Subject.Uuid,
                SubjectCode = assignment.Subject.Code,
                SubjectName = assignment.Subject.Name,
                SectionUuid = assignment.Section?.Uuid ?? assignment.LearningGroup?.Uuid ?? Guid.Empty,
                SectionResourceUuids = assignment.Section is not null
                    ? [assignment.Section.Uuid] : memberSections.Select(item => item.Uuid).ToList(),
                AllowedTimeSlotUuids = allowedSlots.Select(slot => slot.Uuid).ToList(),
                SectionName = assignment.Section?.Name ?? assignment.LearningGroup?.Name ?? string.Empty,
                StudentCount = assignment.Section?.StudentCount ?? memberSections.Sum(item => item.StudentCount),
                RequiredRoomType = string.IsNullOrWhiteSpace(assignment.RequiredRoomType)
                    ? assignment.Subject.RequiredRoomType : assignment.RequiredRoomType,
                PreferredRoomUuid = assignment.PreferredRoom is { } preferred && roomIds.Contains(preferred.Id)
                    ? preferred.Uuid : null,
                MeetingsPerWeek = assignment.MeetingsPerWeek,
                MeetingDurationMinutes = assignment.MeetingDurationMinutes,
                ConsecutivePeriods = assignment.ConsecutivePeriods
            };
        }).ToList();
        var (locked, baseline) = await GetBaselineAsync(
            schoolId, baselineVersionId, scope, scopeUuid, assignmentSnapshots, rooms.Select(room => room.Uuid).ToHashSet(),
            slots.Select(slot => slot.Uuid).ToHashSet(), cancellationToken);
        return new SchedulingProblem
        {
            SchemaVersion = 1,
            SchoolUuid = schoolUuid,
            SchoolYearUuid = schoolYearUuid,
            AcademicTermUuid = term.Uuid,
            InputRevision = term.SchedulingInputRevision,
            Seed = seed,
            TimeLimitMs = timeLimitMs,
            Policy = new SchedulingPolicy
            {
                OptimizationPreset = policyValues?.OptimizationPreset ?? "balanced",
                MaxConsecutivePeriods = policyValues?.MaxConsecutivePeriods ?? 4,
                MinimizeTeacherGapsWeight = policyValues?.MinimizeTeacherGapsWeight ?? 70,
                MinimizeSectionGapsWeight = policyValues?.MinimizeSectionGapsWeight ?? 70,
                DistributeSubjectsWeight = policyValues?.DistributeSubjectsWeight ?? 80,
                MinimizeRoomTransfersWeight = policyValues?.MinimizeRoomTransfersWeight ?? 40,
                PreferredPeriodsWeight = policyValues?.PreferredPeriodsWeight ?? 60,
                ReduceConsecutiveWeight = policyValues?.ReduceConsecutiveWeight ?? 60,
                DesignatedRoomsWeight = policyValues?.DesignatedRoomsWeight ?? 50,
                BalanceEarlyLateWeight = policyValues?.BalanceEarlyLateWeight ?? 35,
                PreserveExistingWeight = policyValues?.PreserveExistingWeight ?? 90
            },
            Teachers = teachers.Select(teacher => new TeacherSnapshot
            {
                Uuid = teacher.Uuid,
                DisplayName = string.Join(' ', new[] { teacher.FirstName, teacher.MiddleName, teacher.LastName }
                    .Where(value => !string.IsNullOrWhiteSpace(value))),
                QualifiedSubjectUuids = teacher.Specializations.Where(item => item.Subject.IsActive)
                    .Select(item => item.Subject.Uuid).Distinct().ToList(),
                Availability = GetAvailableWindows(teacherWindows[teacher.Id], preferredOnly: false),
                PreferredAvailability = GetAvailableWindows(teacherWindows[teacher.Id], preferredOnly: true),
                MaxDailyMinutes = teacher.MaxDailyMinutes,
                MaxWeeklyMinutes = teacher.MaxWeeklyMinutes
            }).ToList(),
            Rooms = rooms.Select(room => new RoomSnapshot
            {
                Uuid = room.Uuid, Name = room.Name, RoomType = room.RoomType, Capacity = room.Capacity,
                Availability = instructionalAvailability
            }).ToList(),
            TimeSlots = slots.Select(slot => new TimeSlotSnapshot
            {
                Uuid = slot.Uuid, ShiftUuid = slot.Shift.Uuid, Day = slot.DayOfWeek,
                StartMinute = slot.StartsAtMinute, EndMinute = slot.EndsAtMinute, IsInstructional = true
            }).ToList(),
            Assignments = assignmentSnapshots,
            LockedEntries = locked,
            BaselineEntries = baseline
        };
    }

    private static List<AvailabilityWindow> GetAvailableWindows(
        IEnumerable<TeacherAvailabilityWindow> windows, bool preferredOnly)
    {
        var result = new List<AvailabilityWindow>();
        foreach (var day in windows.GroupBy(window => window.DayOfWeek))
        {
            var available = day.Where(window => window.AvailabilityType == "preferred"
                || (!preferredOnly && window.AvailabilityType == "available")).ToArray();
            var unavailable = day.Where(window => window.AvailabilityType == "unavailable").ToArray();
            var boundaries = day.SelectMany(window => new[] { window.StartsAtMinute, window.EndsAtMinute })
                .Distinct().Order().ToArray();
            int? start = null;
            foreach (var (from, until) in boundaries.Zip(boundaries.Skip(1)))
            {
                var usable = available.Any(window => window.StartsAtMinute <= from && window.EndsAtMinute >= until)
                    && !unavailable.Any(window => window.StartsAtMinute < until && window.EndsAtMinute > from);
                if (usable) start ??= from;
                else if (start is int openedAt)
                {
                    result.Add(new AvailabilityWindow { Day = day.Key, StartMinute = openedAt, EndMinute = from });
                    start = null;
                }
            }
            if (start is int startMinute)
                result.Add(new AvailabilityWindow { Day = day.Key, StartMinute = startMinute, EndMinute = boundaries[^1] });
        }
        return result;
    }

    private async Task<(List<LockedEntrySnapshot> Locked, List<BaselineEntrySnapshot> Baseline)> GetBaselineAsync(
        long schoolId, long? baselineVersionId, string scope, Guid? scopeUuid,
        IReadOnlyCollection<AssignmentSnapshot> assignments, HashSet<Guid> rooms, HashSet<Guid> slots,
        CancellationToken cancellationToken)
    {
        if (baselineVersionId is null) return ([], []);
        var entries = await dbContext.ScheduleEntries.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.ScheduleVersionId == baselineVersionId)
            .Select(item => new
            {
                item.Uuid, item.IsLocked, item.MeetingIndex,
                AssignmentLocked = item.TeachingAssignment.IsLocked,
                AssignmentUuid = item.TeachingAssignment.Uuid,
                TeacherUuid = item.TeachingAssignment.Teacher.Uuid,
                TargetUuid = item.TeachingAssignment.Section != null
                    ? item.TeachingAssignment.Section.Uuid : item.TeachingAssignment.LearningGroup!.Uuid,
                RoomUuid = item.Room.Uuid,
                SlotUuid = item.ScheduleTimeSlot != null ? (Guid?)item.ScheduleTimeSlot.Uuid : null
            }).ToArrayAsync(cancellationToken);
        var assignmentByUuid = assignments.ToDictionary(assignment => assignment.Uuid);
        var locked = new List<LockedEntrySnapshot>();
        var baseline = new List<BaselineEntrySnapshot>();
        foreach (var entry in entries)
        {
            var assignment = assignmentByUuid.GetValueOrDefault(entry.AssignmentUuid);
            var outsideScope = scope switch
            {
                "teacher" => entry.TeacherUuid != scopeUuid,
                "section" => entry.TargetUuid != scopeUuid
                    && (scopeUuid is not Guid sectionUuid || assignment?.SectionResourceUuids.Contains(sectionUuid) != true),
                _ => false
            };
            var mustKeep = entry.IsLocked || outsideScope || (scope != "full" && entry.AssignmentLocked);
            if (assignment is null || entry.MeetingIndex >= assignment.MeetingsPerWeek
                || entry.SlotUuid is not Guid slotUuid || !slots.Contains(slotUuid) || !rooms.Contains(entry.RoomUuid))
            {
                if (mustKeep)
                    throw new AppException("A fixed placement is no longer valid. Select a current baseline or generate a full draft.");
                continue;
            }
            baseline.Add(new BaselineEntrySnapshot
            {
                AssignmentUuid = assignment.Uuid, MeetingIndex = entry.MeetingIndex,
                TimeSlotUuid = slotUuid, RoomUuid = entry.RoomUuid
            });
            if (mustKeep)
            {
                locked.Add(new LockedEntrySnapshot
                {
                    Uuid = entry.Uuid, AssignmentUuid = assignment.Uuid, MeetingIndex = entry.MeetingIndex,
                    TimeSlotUuid = slotUuid, RoomUuid = entry.RoomUuid, PersistedIsLocked = entry.IsLocked
                });
            }
        }

        var fixedCounts = locked.ToLookup(entry => entry.AssignmentUuid);
        if (assignments.Any(assignment =>
            (scope == "teacher" && assignment.TeacherUuid != scopeUuid
                || scope == "section" && assignment.SectionUuid != scopeUuid
                && (scopeUuid is not Guid sectionUuid || !assignment.SectionResourceUuids.Contains(sectionUuid)))
            && fixedCounts[assignment.Uuid].Count() != assignment.MeetingsPerWeek))
        {
            throw new AppException("The baseline is missing placements outside the selected scope. Generate a full draft first.");
        }

        return (locked, baseline);
    }
}
