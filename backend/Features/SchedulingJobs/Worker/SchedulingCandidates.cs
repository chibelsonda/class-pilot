namespace ClassPilot.Api.Features.SchedulingJobs.Worker;

public static class SchedulingCandidates
{
    public static (IReadOnlyList<Meeting> Meetings, IReadOnlyDictionary<(Guid AssignmentUuid, int MeetingIndex), IReadOnlyList<Candidate>> Candidates)
        Build(SchedulingProblem problem)
    {
        var teachers = problem.Teachers.ToDictionary(item => item.Uuid);
        var rooms = problem.Rooms.ToDictionary(item => item.Uuid);
        var slots = problem.TimeSlots.ToDictionary(item => item.Uuid);
        var assignments = problem.Assignments.ToDictionary(item => item.Uuid);
        var meetings = problem.Assignments
            .SelectMany(assignment => Enumerable.Range(0, assignment.MeetingsPerWeek)
                .Select(index => MeetingFor(assignment, index)))
            .ToArray();

        ValidateReferences(problem, teachers, rooms, slots, assignments, meetings);
        var locked = problem.LockedEntries.ToDictionary(item => (item.AssignmentUuid, item.MeetingIndex));
        var placementOptions = meetings.GroupBy(meeting => meeting.AssignmentUuid).ToDictionary(
            group => group.Key, group => CandidatesFor(problem, group.First(), teachers, rooms));
        var candidates = meetings.ToDictionary(
            meeting => (meeting.AssignmentUuid, meeting.MeetingIndex),
            meeting => locked.TryGetValue((meeting.AssignmentUuid, meeting.MeetingIndex), out var entry)
                ? placementOptions[meeting.AssignmentUuid].Where(candidate =>
                    candidate.RoomUuid == entry.RoomUuid && candidate.TimeSlotUuid == entry.TimeSlotUuid).ToArray()
                : placementOptions[meeting.AssignmentUuid]);
        return (meetings, candidates);
    }

    public static bool Overlaps(int leftStart, int leftEnd, int rightStart, int rightEnd) =>
        leftStart < rightEnd && rightStart < leftEnd;

    public static bool Covers(int start, int end, int candidateStart, int candidateEnd) =>
        start <= candidateStart && candidateEnd <= end;

    public static bool CoveredByWindows(int day, int candidateStart, int candidateEnd, IEnumerable<AvailabilityWindow> windows)
    {
        var coveredUntil = candidateStart;
        foreach (var window in windows.Where(item => item.Day == day && item.EndMinute > candidateStart && item.StartMinute < candidateEnd)
                     .OrderBy(item => item.StartMinute).ThenBy(item => item.EndMinute))
        {
            if (window.StartMinute > coveredUntil) return false;
            coveredUntil = Math.Max(coveredUntil, window.EndMinute);
            if (coveredUntil >= candidateEnd) return true;
        }
        return false;
    }

    public static bool HasPlacement(SchedulingProblem problem, AssignmentSnapshot assignment)
    {
        var teacher = problem.Teachers.FirstOrDefault(item => item.Uuid == assignment.TeacherUuid);
        return teacher is not null && CandidatesFor(problem, MeetingFor(assignment, 0),
            new Dictionary<Guid, TeacherSnapshot> { [teacher.Uuid] = teacher },
            problem.Rooms.ToDictionary(room => room.Uuid)).Count > 0;
    }

    internal static Meeting MeetingFor(AssignmentSnapshot assignment, int index) =>
        new(assignment.Uuid, index, assignment.TeacherUuid, assignment.SubjectUuid,
            assignment.SectionResourceUuids, assignment.AllowedTimeSlotUuids, assignment.StudentCount,
            assignment.RequiredRoomType, assignment.PreferredRoomUuid, assignment.MeetingDurationMinutes,
            assignment.ConsecutivePeriods);

    internal static IReadOnlyList<Candidate> CandidatesFor(
        SchedulingProblem problem,
        Meeting meeting,
        IReadOnlyDictionary<Guid, TeacherSnapshot> teachers,
        IReadOnlyDictionary<Guid, RoomSnapshot> rooms,
        Guid? requiredAnchor = null)
    {
        if (!teachers.TryGetValue(meeting.TeacherUuid, out var teacher)
            || !teacher.QualifiedSubjectUuids.Contains(meeting.SubjectUuid)
            || meeting.ConsecutivePeriods > problem.Policy.MaxConsecutivePeriods
            || meeting.DurationMinutes > teacher.MaxDailyMinutes) return [];
        var allowed = meeting.AllowedTimeSlotUuids.ToHashSet();
        var instructional = problem.TimeSlots
            .Where(slot => slot.IsInstructional && allowed.Contains(slot.Uuid))
            .OrderBy(slot => slot.Day).ThenBy(slot => slot.ShiftUuid).ThenBy(slot => slot.StartMinute).ThenBy(slot => slot.Uuid)
            .ToArray();
        var nextSlots = new Dictionary<(int Day, Guid ShiftUuid, int StartMinute), TimeSlotSnapshot>();
        foreach (var slot in instructional)
        {
            if (!nextSlots.TryAdd((slot.Day, slot.ShiftUuid, slot.StartMinute), slot))
                throw new SchedulingContractException("Problem contains ambiguous instructional slot boundaries.");
        }

        var blocks = new List<IReadOnlyList<TimeSlotSnapshot>>();
        foreach (var first in instructional)
        {
            if (requiredAnchor is Guid anchor && first.Uuid != anchor) continue;
            var block = new List<TimeSlotSnapshot> { first };
            while (block.Count < meeting.ConsecutivePeriods)
            {
                var previous = block[^1];
                if (!nextSlots.TryGetValue((first.Day, first.ShiftUuid, previous.EndMinute), out var following)
                    || block.Contains(following)) break;
                block.Add(following);
            }
            if (block.Count == meeting.ConsecutivePeriods
                && block[^1].EndMinute - first.StartMinute == meeting.DurationMinutes
                && CoversAvailability(first, block[^1], teacher.Availability))
                blocks.Add(block);
        }

        var result = new List<Candidate>();
        foreach (var block in blocks)
        {
            var first = block[0];
            var last = block[^1];
            foreach (var room in rooms.Values)
            {
                if (!RoomFits(room.RoomType, room.Capacity, meeting.RequiredRoomType, meeting.StudentCount)
                    || !CoveredByWindows(first.Day, first.StartMinute, last.EndMinute, room.Availability)) continue;
                result.Add(new Candidate(first.Uuid, block.Select(item => item.Uuid).ToArray(), room.Uuid,
                    first.Day, first.StartMinute, last.EndMinute));
            }
        }
        return result.OrderBy(item => item.Day).ThenBy(item => item.StartMinute).ThenBy(item => item.RoomUuid).ThenBy(item => item.TimeSlotUuid).ToArray();
    }

    internal static bool RoomFits(string roomType, int capacity, string? requiredType, int students) =>
        capacity >= students && (string.IsNullOrEmpty(requiredType)
            || string.Equals(roomType, requiredType, StringComparison.OrdinalIgnoreCase));

    private static bool CoversAvailability(TimeSlotSnapshot first, TimeSlotSnapshot last, IEnumerable<AvailabilityWindow> windows) =>
        windows.Any(window => window.Day == first.Day && Covers(window.StartMinute, window.EndMinute, first.StartMinute, last.EndMinute));

    private static void ValidateReferences(
        SchedulingProblem problem,
        IReadOnlyDictionary<Guid, TeacherSnapshot> teachers,
        IReadOnlyDictionary<Guid, RoomSnapshot> rooms,
        IReadOnlyDictionary<Guid, TimeSlotSnapshot> slots,
        IReadOnlyDictionary<Guid, AssignmentSnapshot> assignments,
        IReadOnlyList<Meeting> meetings)
    {
        foreach (var assignment in problem.Assignments)
        {
            if (!teachers.TryGetValue(assignment.TeacherUuid, out var teacher)) throw new SchedulingContractException("Assignment references a missing teacher UUID.");
            if (!teacher.QualifiedSubjectUuids.Contains(assignment.SubjectUuid)) throw new SchedulingContractException("Assignment references an unqualified teacher.");
            if (assignment.PreferredRoomUuid.HasValue && !rooms.ContainsKey(assignment.PreferredRoomUuid.Value)) throw new SchedulingContractException("Assignment references a missing preferred room UUID.");
            if (assignment.AllowedTimeSlotUuids.Any(item => !slots.ContainsKey(item))) throw new SchedulingContractException("Assignment references a missing allowed time-slot UUID.");
        }
        var meetingKeys = meetings.Select(item => (item.AssignmentUuid, item.MeetingIndex)).ToHashSet();
        foreach (var entry in problem.LockedEntries)
        {
            if (!meetingKeys.Contains((entry.AssignmentUuid, entry.MeetingIndex)) || !assignments.ContainsKey(entry.AssignmentUuid)
                || !rooms.ContainsKey(entry.RoomUuid) || !slots.ContainsKey(entry.TimeSlotUuid))
                throw new SchedulingContractException("Locked entry references a missing meeting, room, or time slot.");
        }
        var baselineKeys = new HashSet<(Guid, int)>();
        foreach (var entry in problem.BaselineEntries)
        {
            if (!meetingKeys.Contains((entry.AssignmentUuid, entry.MeetingIndex)) || !assignments.ContainsKey(entry.AssignmentUuid)
                || !rooms.ContainsKey(entry.RoomUuid) || !slots.ContainsKey(entry.TimeSlotUuid)
                || !baselineKeys.Add((entry.AssignmentUuid, entry.MeetingIndex)))
                throw new SchedulingContractException("Baseline entry references a missing or duplicate meeting.");
        }
    }
}
