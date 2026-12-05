using System.Diagnostics;
using Google.OrTools.Sat;

namespace ClassPilot.Api.Features.SchedulingJobs.Worker;

public static class SchedulingSolver
{
    private const int ObjectiveScale = 120;

    public static SolveResult Solve(SchedulingProblem problem, CancellationToken cancellationToken)
    {
        problem.Validate();
        var stopwatch = Stopwatch.StartNew();
        if (cancellationToken.IsCancellationRequested)
            return new("timed_out", [], 0, 0, null);

        var (meetings, candidates) = SchedulingCandidates.Build(problem);
        if (meetings.Any(meeting => candidates[(meeting.AssignmentUuid, meeting.MeetingIndex)].Count == 0))
            return new("infeasible", [], stopwatch.ElapsedMilliseconds, 0, null);

        var model = new CpModel();
        var variables = new Dictionary<(int MeetingIndex, int CandidateIndex), BoolVar>();
        var objective = new List<LinearExpr>();
        var baseline = problem.BaselineEntries.ToDictionary(item => (item.AssignmentUuid, item.MeetingIndex));

        for (var meetingIndex = 0; meetingIndex < meetings.Count; meetingIndex++)
        {
            var meeting = meetings[meetingIndex];
            var meetingVariables = new List<BoolVar>();
            var meetingCandidates = candidates[(meeting.AssignmentUuid, meeting.MeetingIndex)];
            for (var candidateIndex = 0; candidateIndex < meetingCandidates.Count; candidateIndex++)
            {
                var variable = model.NewBoolVar($"meeting_{meetingIndex}_candidate_{candidateIndex}");
                variables[(meetingIndex, candidateIndex)] = variable;
                meetingVariables.Add(variable);
                var penalty = CandidatePenalty(problem, meeting, meetingCandidates[candidateIndex], baseline.GetValueOrDefault((meeting.AssignmentUuid, meeting.MeetingIndex)));
                if (penalty != 0) objective.Add(penalty * variable);
            }
            model.AddExactlyOne(meetingVariables);
        }

        AddCollisionConstraints(model, variables, meetings, candidates);
        AddTeacherLoadConstraints(model, variables, meetings, candidates, problem);
        var occupancy = AddResourceOccupancy(model, variables, meetings, candidates, problem);
        AddConsecutiveConstraints(model, occupancy, problem);
        AddGapPenalties(model, objective, occupancy, problem);
        AddRoomTransferPenalties(model, objective, variables, meetings, candidates, problem);
        AddDistributionPenalties(model, objective, variables, meetings, candidates, problem);
        model.Minimize(objective.Count == 0 ? LinearExpr.Constant(0) : LinearExpr.Sum(objective));

        using var solver = new CpSolver();
        solver.StringParameters = $"max_time_in_seconds:{problem.TimeLimitMs / 1000.0:R} random_seed:{Math.Abs((long)problem.Seed) % 2_147_483_647} num_search_workers:1";
        using var cancellationRegistration = cancellationToken.Register(solver.StopSearch);
        var status = solver.Solve(model);
        var elapsed = stopwatch.ElapsedMilliseconds;
        var branches = solver.NumBranches();
        if (status == CpSolverStatus.ModelInvalid) throw new SchedulingContractException("OR-Tools rejected the scheduling model.");
        if (status == CpSolverStatus.Infeasible) return new("infeasible", [], elapsed, branches, null);
        if (status is not (CpSolverStatus.Feasible or CpSolverStatus.Optimal)) return new("timed_out", [], elapsed, branches, null);

        var locked = problem.LockedEntries.ToDictionary(item => (item.AssignmentUuid, item.MeetingIndex));
        var entries = new List<GeneratedEntry>(meetings.Count);
        for (var meetingIndex = 0; meetingIndex < meetings.Count; meetingIndex++)
        {
            var meeting = meetings[meetingIndex];
            var meetingCandidates = candidates[(meeting.AssignmentUuid, meeting.MeetingIndex)];
            var selected = Enumerable.Range(0, meetingCandidates.Count)
                .Where(candidateIndex => solver.BooleanValue(variables[(meetingIndex, candidateIndex)]))
                .ToArray();
            if (selected.Length != 1) throw new SchedulingContractException("OR-Tools returned an incomplete meeting selection.");
            var candidate = meetingCandidates[selected[0]];
            entries.Add(new GeneratedEntry(meeting.AssignmentUuid, meeting.MeetingIndex, candidate.RoomUuid,
                candidate.TimeSlotUuid, candidate.TimeSlotUuids, locked.GetValueOrDefault((meeting.AssignmentUuid, meeting.MeetingIndex))?.PersistedIsLocked ?? false));
        }

        ValidateResult(problem, meetings, candidates, entries);
        return new("feasible", entries, elapsed, branches, solver.ObjectiveValue / ObjectiveScale);
    }

    private static int CandidatePenalty(SchedulingProblem problem, Meeting meeting, Candidate candidate, BaselineEntrySnapshot? baseline)
    {
        var teacher = problem.Teachers.Single(item => item.Uuid == meeting.TeacherUuid);
        var penalty = 0;
        if (teacher.PreferredAvailability.Count > 0 && !teacher.PreferredAvailability.Any(window =>
                window.Day == candidate.Day && SchedulingCandidates.Covers(window.StartMinute, window.EndMinute, candidate.StartMinute, candidate.EndMinute)))
            penalty += ObjectiveScale * problem.Policy.PreferredPeriodsWeight;
        if (meeting.PreferredRoomUuid.HasValue && candidate.RoomUuid != meeting.PreferredRoomUuid.Value)
            penalty += ObjectiveScale * problem.Policy.DesignatedRoomsWeight;
        if (baseline is not null && (candidate.TimeSlotUuid != baseline.TimeSlotUuid || candidate.RoomUuid != baseline.RoomUuid))
            penalty += ObjectiveScale * problem.Policy.PreserveExistingWeight;
        var daySlots = problem.TimeSlots.Where(item => item.IsInstructional && item.Day == candidate.Day).ToArray();
        if (daySlots.Length > 0 && (candidate.StartMinute == daySlots.Min(item => item.StartMinute)
                || candidate.EndMinute == daySlots.Max(item => item.EndMinute)))
            penalty += ObjectiveScale / 2 * problem.Policy.BalanceEarlyLateWeight;
        return penalty;
    }

    private static void AddCollisionConstraints(
        CpModel model,
        IReadOnlyDictionary<(int MeetingIndex, int CandidateIndex), BoolVar> variables,
        IReadOnlyList<Meeting> meetings,
        IReadOnlyDictionary<(Guid AssignmentUuid, int MeetingIndex), IReadOnlyList<Candidate>> candidates)
    {
        for (var leftMeetingIndex = 0; leftMeetingIndex < meetings.Count; leftMeetingIndex++)
        for (var leftCandidateIndex = 0; leftCandidateIndex < candidates[(meetings[leftMeetingIndex].AssignmentUuid, meetings[leftMeetingIndex].MeetingIndex)].Count; leftCandidateIndex++)
        {
            var leftMeeting = meetings[leftMeetingIndex];
            var left = candidates[(leftMeeting.AssignmentUuid, leftMeeting.MeetingIndex)][leftCandidateIndex];
            for (var rightMeetingIndex = leftMeetingIndex + 1; rightMeetingIndex < meetings.Count; rightMeetingIndex++)
            for (var rightCandidateIndex = 0; rightCandidateIndex < candidates[(meetings[rightMeetingIndex].AssignmentUuid, meetings[rightMeetingIndex].MeetingIndex)].Count; rightCandidateIndex++)
            {
                var rightMeeting = meetings[rightMeetingIndex];
                var right = candidates[(rightMeeting.AssignmentUuid, rightMeeting.MeetingIndex)][rightCandidateIndex];
                if (left.Day != right.Day || !SchedulingCandidates.Overlaps(left.StartMinute, left.EndMinute, right.StartMinute, right.EndMinute)) continue;
                if (leftMeeting.TeacherUuid == rightMeeting.TeacherUuid || left.RoomUuid == right.RoomUuid
                    || leftMeeting.SectionResourceUuids.Intersect(rightMeeting.SectionResourceUuids).Any())
                    model.Add(variables[(leftMeetingIndex, leftCandidateIndex)] + variables[(rightMeetingIndex, rightCandidateIndex)] <= 1);
            }
        }
    }

    private static void AddTeacherLoadConstraints(
        CpModel model,
        IReadOnlyDictionary<(int MeetingIndex, int CandidateIndex), BoolVar> variables,
        IReadOnlyList<Meeting> meetings,
        IReadOnlyDictionary<(Guid AssignmentUuid, int MeetingIndex), IReadOnlyList<Candidate>> candidates,
        SchedulingProblem problem)
    {
        foreach (var teacher in problem.Teachers)
        {
            var weeklyVariables = new List<BoolVar>();
            var weeklyWeights = new List<long>();
            for (var meetingIndex = 0; meetingIndex < meetings.Count; meetingIndex++)
            {
                var meeting = meetings[meetingIndex];
                if (meeting.TeacherUuid != teacher.Uuid) continue;
                var meetingCandidates = candidates[(meeting.AssignmentUuid, meeting.MeetingIndex)];
                for (var candidateIndex = 0; candidateIndex < meetingCandidates.Count; candidateIndex++)
                {
                    weeklyVariables.Add(variables[(meetingIndex, candidateIndex)]);
                    weeklyWeights.Add(meeting.DurationMinutes);
                }
            }
            if (weeklyVariables.Count > 0) model.Add(LinearExpr.WeightedSum(weeklyVariables, weeklyWeights) <= teacher.MaxWeeklyMinutes);
            foreach (var day in Enumerable.Range(1, 6))
            {
                var dailyVariables = new List<BoolVar>();
                var dailyWeights = new List<long>();
                for (var meetingIndex = 0; meetingIndex < meetings.Count; meetingIndex++)
                {
                    var meeting = meetings[meetingIndex];
                    if (meeting.TeacherUuid != teacher.Uuid) continue;
                    var meetingCandidates = candidates[(meeting.AssignmentUuid, meeting.MeetingIndex)];
                    for (var candidateIndex = 0; candidateIndex < meetingCandidates.Count; candidateIndex++)
                    {
                        if (meetingCandidates[candidateIndex].Day != day) continue;
                        dailyVariables.Add(variables[(meetingIndex, candidateIndex)]);
                        dailyWeights.Add(meeting.DurationMinutes);
                    }
                }
                if (dailyVariables.Count > 0) model.Add(LinearExpr.WeightedSum(dailyVariables, dailyWeights) <= teacher.MaxDailyMinutes);
            }
        }
    }

    private static Dictionary<(string Kind, Guid ResourceUuid, int Day, int Start, int End), BoolVar> AddResourceOccupancy(
        CpModel model,
        IReadOnlyDictionary<(int MeetingIndex, int CandidateIndex), BoolVar> variables,
        IReadOnlyList<Meeting> meetings,
        IReadOnlyDictionary<(Guid AssignmentUuid, int MeetingIndex), IReadOnlyList<Candidate>> candidates,
        SchedulingProblem problem)
    {
        var slots = problem.TimeSlots.ToDictionary(item => item.Uuid);
        var groups = new Dictionary<(string, Guid, int, int, int), List<BoolVar>>();
        for (var meetingIndex = 0; meetingIndex < meetings.Count; meetingIndex++)
        {
            var meeting = meetings[meetingIndex];
            var meetingCandidates = candidates[(meeting.AssignmentUuid, meeting.MeetingIndex)];
            for (var candidateIndex = 0; candidateIndex < meetingCandidates.Count; candidateIndex++)
            {
                var candidate = meetingCandidates[candidateIndex];
                var resources = new[] { ("teacher", meeting.TeacherUuid) }.Concat(
                    meeting.SectionResourceUuids.Select(uuid => ("section", uuid))).Append(("room", candidate.RoomUuid));
                foreach (var slotUuid in candidate.TimeSlotUuids)
                {
                    var slot = slots[slotUuid];
                    var period = (slot.StartMinute, slot.EndMinute);
                    foreach (var resource in resources)
                    {
                        var key = (resource.Item1, resource.Item2, candidate.Day, period.Item1, period.Item2);
                        if (!groups.TryGetValue(key, out var list)) groups[key] = list = [];
                        list.Add(variables[(meetingIndex, candidateIndex)]);
                    }
                }
            }
        }
        var result = new Dictionary<(string, Guid, int, int, int), BoolVar>();
        foreach (var group in groups)
        {
            var occupied = model.NewBoolVar($"occupied_{result.Count}");
            model.Add(occupied == LinearExpr.Sum(group.Value));
            result[group.Key] = occupied;
        }
        return result;
    }

    private static void AddConsecutiveConstraints(
        CpModel model,
        IReadOnlyDictionary<(string Kind, Guid ResourceUuid, int Day, int Start, int End), BoolVar> occupancy,
        SchedulingProblem problem)
    {
        foreach (var teacher in problem.Teachers)
        foreach (var day in Enumerable.Range(1, 6))
        {
            var periods = problem.TimeSlots.Where(slot => slot.IsInstructional && slot.Day == day)
                .Select(slot => (slot.StartMinute, slot.EndMinute)).Distinct().OrderBy(item => item.StartMinute).ToArray();
            for (var start = 0; start + problem.Policy.MaxConsecutivePeriods < periods.Length; start++)
            {
                var window = periods.Skip(start).Take(problem.Policy.MaxConsecutivePeriods + 1).ToArray();
                if (window.Zip(window.Skip(1), (left, right) => left.EndMinute == right.StartMinute).Any(value => !value)) continue;
                var values = window.Select(period => occupancy.GetValueOrDefault(("teacher", teacher.Uuid, day, period.StartMinute, period.EndMinute)))
                    .Where(value => value is not null).Cast<BoolVar>().ToArray();
                if (values.Length > problem.Policy.MaxConsecutivePeriods) model.Add(LinearExpr.Sum(values) <= problem.Policy.MaxConsecutivePeriods);
            }
        }
    }

    private static void AddGapPenalties(
        CpModel model,
        List<LinearExpr> objective,
        IReadOnlyDictionary<(string Kind, Guid ResourceUuid, int Day, int Start, int End), BoolVar> occupancy,
        SchedulingProblem problem)
    {
        foreach (var group in occupancy.GroupBy(item => (item.Key.Kind, item.Key.ResourceUuid, item.Key.Day)))
        {
            var weight = group.Key.Kind == "teacher" ? problem.Policy.MinimizeTeacherGapsWeight : problem.Policy.MinimizeSectionGapsWeight;
            if (weight == 0) continue;
            var periods = group.Select(item => (item.Key.Start, item.Key.End)).OrderBy(item => item.Start).ToArray();
            for (var index = 1; index < periods.Length - 1; index++)
            {
                var before = periods.Take(index).Select(period => occupancy[(group.Key.Kind, group.Key.ResourceUuid, group.Key.Day, period.Start, period.End)]).ToArray();
                var after = periods.Skip(index + 1).Select(period => occupancy[(group.Key.Kind, group.Key.ResourceUuid, group.Key.Day, period.Start, period.End)]).ToArray();
                var spans = And(model, Max(model, before, $"before_{group.Key.ResourceUuid}_{index}"), Max(model, after, $"after_{group.Key.ResourceUuid}_{index}"), $"gap_span_{group.Key.ResourceUuid}_{index}");
                var current = occupancy[(group.Key.Kind, group.Key.ResourceUuid, group.Key.Day, periods[index].Start, periods[index].End)];
                var gap = And(model, spans, Not(model, current, $"not_gap_{group.Key.ResourceUuid}_{index}"), $"gap_{group.Key.ResourceUuid}_{index}");
                objective.Add(2L * (periods[index].End - periods[index].Start) * weight * gap);
            }
        }
    }

    private static void AddRoomTransferPenalties(CpModel model, List<LinearExpr> objective,
        IReadOnlyDictionary<(int MeetingIndex, int CandidateIndex), BoolVar> variables,
        IReadOnlyList<Meeting> meetings, IReadOnlyDictionary<(Guid AssignmentUuid, int MeetingIndex), IReadOnlyList<Candidate>> candidates, SchedulingProblem problem)
    {
        var weight = ObjectiveScale * problem.Policy.MinimizeRoomTransfersWeight;
        if (weight == 0) return;
        for (var leftMeetingIndex = 0; leftMeetingIndex < meetings.Count; leftMeetingIndex++)
        for (var leftCandidateIndex = 0; leftCandidateIndex < candidates[(meetings[leftMeetingIndex].AssignmentUuid, meetings[leftMeetingIndex].MeetingIndex)].Count; leftCandidateIndex++)
        {
            var left = candidates[(meetings[leftMeetingIndex].AssignmentUuid, meetings[leftMeetingIndex].MeetingIndex)][leftCandidateIndex];
            for (var rightMeetingIndex = 0; rightMeetingIndex < meetings.Count; rightMeetingIndex++)
            for (var rightCandidateIndex = 0; rightCandidateIndex < candidates[(meetings[rightMeetingIndex].AssignmentUuid, meetings[rightMeetingIndex].MeetingIndex)].Count; rightCandidateIndex++)
            {
                if (leftMeetingIndex == rightMeetingIndex) continue;
                var right = candidates[(meetings[rightMeetingIndex].AssignmentUuid, meetings[rightMeetingIndex].MeetingIndex)][rightCandidateIndex];
                if (left.Day != right.Day || left.EndMinute != right.StartMinute || left.RoomUuid == right.RoomUuid) continue;
                objective.Add(weight * And(model, variables[(leftMeetingIndex, leftCandidateIndex)], variables[(rightMeetingIndex, rightCandidateIndex)], $"room_transfer_{leftMeetingIndex}_{leftCandidateIndex}_{rightMeetingIndex}_{rightCandidateIndex}"));
            }
        }
    }

    private static void AddDistributionPenalties(CpModel model, List<LinearExpr> objective,
        IReadOnlyDictionary<(int MeetingIndex, int CandidateIndex), BoolVar> variables,
        IReadOnlyList<Meeting> meetings, IReadOnlyDictionary<(Guid AssignmentUuid, int MeetingIndex), IReadOnlyList<Candidate>> candidates, SchedulingProblem problem)
    {
        var weight = ObjectiveScale * problem.Policy.DistributeSubjectsWeight;
        if (weight == 0) return;
        foreach (var assignmentGroup in meetings.Select((meeting, index) => (meeting, index)).GroupBy(item => item.meeting.AssignmentUuid))
        foreach (var day in Enumerable.Range(1, 6))
        {
            var dayVariables = assignmentGroup.SelectMany(item => candidates[(item.meeting.AssignmentUuid, item.meeting.MeetingIndex)]
                .Select((candidate, candidateIndex) => (candidate, variable: variables[(item.index, candidateIndex)])))
                .Where(item => item.candidate.Day == day).Select(item => item.variable).ToArray();
            if (dayVariables.Length < 2) continue;
            var present = Max(model, dayVariables, $"assignment_day_{assignmentGroup.Key}_{day}");
            objective.Add(weight * (LinearExpr.Sum(dayVariables) - present));
        }
    }

    private static BoolVar Max(CpModel model, IReadOnlyList<BoolVar> variables, string name)
    {
        var result = model.NewBoolVar(name);
        model.AddMaxEquality(result, variables);
        return result;
    }

    private static BoolVar Not(CpModel model, BoolVar value, string name)
    {
        var result = model.NewBoolVar(name);
        model.Add(result + value == 1);
        return result;
    }

    private static BoolVar And(CpModel model, BoolVar left, BoolVar right, string name)
    {
        var result = model.NewBoolVar(name);
        model.Add(result <= left);
        model.Add(result <= right);
        model.Add(result >= left + right - 1);
        return result;
    }

    public static void ValidateResult(SchedulingProblem problem, IReadOnlyList<Meeting> meetings,
        IReadOnlyDictionary<(Guid AssignmentUuid, int MeetingIndex), IReadOnlyList<Candidate>> candidates,
        IReadOnlyList<GeneratedEntry> entries)
    {
        if (entries.Count != meetings.Count) throw new SchedulingContractException("Solver result does not contain the expected meeting count.");
        var meetingByKey = meetings.ToDictionary(item => (item.AssignmentUuid, item.MeetingIndex));
        var selected = new List<(Meeting Meeting, Candidate Candidate)>();
        foreach (var entry in entries)
        {
            if (!meetingByKey.TryGetValue((entry.AssignmentUuid, entry.MeetingIndex), out var meeting)) throw new SchedulingContractException("Solver result contains an unknown meeting.");
            var matches = candidates[(entry.AssignmentUuid, entry.MeetingIndex)].Where(candidate => candidate.RoomUuid == entry.RoomUuid
                && candidate.TimeSlotUuid == entry.TimeSlotUuid && candidate.TimeSlotUuids.SequenceEqual(entry.TimeSlotUuids)).ToArray();
            if (matches.Length != 1) throw new SchedulingContractException("Solver result contains an invalid room/time candidate.");
            selected.Add((meeting, matches[0]));
        }
        foreach (var pair in selected.SelectMany((left, index) => selected.Skip(index + 1).Select(right => (left, right))))
        {
            if (pair.left.Candidate.Day != pair.right.Candidate.Day || !SchedulingCandidates.Overlaps(pair.left.Candidate.StartMinute, pair.left.Candidate.EndMinute, pair.right.Candidate.StartMinute, pair.right.Candidate.EndMinute)) continue;
            if (pair.left.Meeting.TeacherUuid == pair.right.Meeting.TeacherUuid || pair.left.Candidate.RoomUuid == pair.right.Candidate.RoomUuid || pair.left.Meeting.SectionResourceUuids.Intersect(pair.right.Meeting.SectionResourceUuids).Any())
                throw new SchedulingContractException("Solver result contains a resource collision.");
        }
        foreach (var teacher in problem.Teachers)
        {
            var teacherEntries = selected.Where(item => item.Meeting.TeacherUuid == teacher.Uuid).ToArray();
            if (teacherEntries.Sum(item => item.Meeting.DurationMinutes) > teacher.MaxWeeklyMinutes) throw new SchedulingContractException("Solver result exceeds a weekly teacher load.");
            foreach (var day in Enumerable.Range(1, 6))
            {
                var dayEntries = teacherEntries.Where(item => item.Candidate.Day == day).OrderBy(item => item.Candidate.StartMinute).ToArray();
                if (dayEntries.Sum(item => item.Meeting.DurationMinutes) > teacher.MaxDailyMinutes) throw new SchedulingContractException("Solver result exceeds a daily teacher load.");
                var consecutive = 0;
                var previousEnd = -1;
                foreach (var item in dayEntries)
                {
                    consecutive = previousEnd == item.Candidate.StartMinute ? consecutive + item.Candidate.TimeSlotUuids.Count : item.Candidate.TimeSlotUuids.Count;
                    if (consecutive > problem.Policy.MaxConsecutivePeriods) throw new SchedulingContractException("Solver result exceeds the consecutive teaching limit.");
                    previousEnd = item.Candidate.EndMinute;
                }
            }
        }
        var locked = problem.LockedEntries.ToDictionary(item => (item.AssignmentUuid, item.MeetingIndex));
        foreach (var entry in entries)
        {
            var expected = locked.GetValueOrDefault((entry.AssignmentUuid, entry.MeetingIndex))?.PersistedIsLocked ?? false;
            if (entry.IsLocked != expected) throw new SchedulingContractException("Solver result changed a persisted lock state.");
        }
    }
}
