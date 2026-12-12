namespace ClassPilot.Api.Features.SchedulingJobs.Worker;

internal static class SchedulingResultValidator
{
    internal sealed record Placement(
        Guid AssignmentUuid, int MeetingIndex, Guid RoomUuid, Guid TimeSlotUuid,
        bool IsLocked, IReadOnlyList<Guid>? SlotBlock);

    internal sealed record ValidatedPlacement(Placement Request, Meeting Meeting, Candidate Candidate);

    public static IReadOnlyList<ValidatedPlacement> Validate(
        SchedulingProblem problem, IReadOnlyCollection<Placement> placements, bool requireComplete)
    {
        var assignmentByUuid = problem.Assignments.ToDictionary(item => item.Uuid);
        var teachers = problem.Teachers.ToDictionary(item => item.Uuid);
        var rooms = problem.Rooms.ToDictionary(item => item.Uuid);
        var fixedEntries = problem.LockedEntries.ToDictionary(item => (item.AssignmentUuid, item.MeetingIndex));
        var seen = new HashSet<(Guid, int)>();
        var results = new List<ValidatedPlacement>(placements.Count);

        foreach (var placement in placements)
        {
            var key = (placement.AssignmentUuid, placement.MeetingIndex);
            if (!assignmentByUuid.TryGetValue(placement.AssignmentUuid, out var assignment)
                || placement.MeetingIndex < 0 || placement.MeetingIndex >= assignment.MeetingsPerWeek
                || !seen.Add(key))
            {
                throw new SchedulingContractException("The schedule contains an unknown or duplicate meeting.");
            }

            if (!rooms.TryGetValue(placement.RoomUuid, out var room))
                throw new SchedulingContractException("The schedule references an unavailable room.");

            var fixedEntry = fixedEntries.GetValueOrDefault(key);
            if (placement.IsLocked != (fixedEntry?.PersistedIsLocked ?? false)
                || (fixedEntry is not null && (fixedEntry.RoomUuid != placement.RoomUuid || fixedEntry.TimeSlotUuid != placement.TimeSlotUuid)))
                throw new SchedulingContractException("The schedule changes a fixed placement or its lock state.");

            var meeting = SchedulingCandidates.MeetingFor(assignment, placement.MeetingIndex);
            var candidate = SchedulingCandidates.CandidatesFor(problem, meeting, teachers,
                new Dictionary<Guid, RoomSnapshot> { [room.Uuid] = room }, placement.TimeSlotUuid).SingleOrDefault();
            if (candidate is null || (placement.SlotBlock is not null
                && !candidate.TimeSlotUuids.SequenceEqual(placement.SlotBlock)))
                throw new SchedulingContractException("A placement violates the shift, time block, teacher availability, or room requirements.");

            results.Add(new ValidatedPlacement(placement, meeting, candidate));
        }

        if (requireComplete && (placements.Count != problem.Assignments.Sum(item => item.MeetingsPerWeek)
            || fixedEntries.Keys.Any(key => !seen.Contains(key))))
            throw new SchedulingContractException("The schedule does not include every required meeting.");

        ValidateCollisions(results);
        foreach (var teacherEntries in results.GroupBy(item => item.Meeting.TeacherUuid))
        {
            var teacher = teachers[teacherEntries.Key];
            if (teacherEntries.Sum(item => item.Meeting.DurationMinutes) > teacher.MaxWeeklyMinutes)
                throw new SchedulingContractException("The schedule exceeds a weekly teacher workload limit.");
            foreach (var day in teacherEntries.GroupBy(item => item.Candidate.Day))
            {
                if (day.Sum(item => item.Meeting.DurationMinutes) > teacher.MaxDailyMinutes)
                    throw new SchedulingContractException("The schedule exceeds a daily teacher workload limit.");
                var consecutive = 0;
                var previousEnd = -1;
                foreach (var item in day.OrderBy(item => item.Candidate.StartMinute))
                {
                    var periods = item.Candidate.TimeSlotUuids.Count;
                    consecutive = previousEnd == item.Candidate.StartMinute ? consecutive + periods : periods;
                    if (consecutive > problem.Policy.MaxConsecutivePeriods)
                        throw new SchedulingContractException("The schedule exceeds the consecutive teaching limit.");
                    previousEnd = item.Candidate.EndMinute;
                }
            }
        }
        return results;
    }

    private static void ValidateCollisions(IEnumerable<ValidatedPlacement> placements)
    {
        var bookings = placements.SelectMany(placement =>
            placement.Meeting.SectionResourceUuids.Select(uuid => (Kind: "section", Uuid: uuid))
                .Append(("teacher", placement.Meeting.TeacherUuid))
                .Append(("room", placement.Candidate.RoomUuid))
                .Select(resource => (Resource: resource, Slot: placement.Candidate)));
        foreach (var resourceDay in bookings.GroupBy(item => (item.Resource, item.Slot.Day)))
        {
            var previousEnd = -1;
            foreach (var booking in resourceDay.OrderBy(item => item.Slot.StartMinute))
            {
                if (booking.Slot.StartMinute < previousEnd)
                    throw new SchedulingContractException("The schedule contains a teacher, room, or section collision.");
                previousEnd = booking.Slot.EndMinute;
            }
        }
    }
}
