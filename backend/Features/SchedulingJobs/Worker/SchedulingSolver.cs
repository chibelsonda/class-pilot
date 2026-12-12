using System.Diagnostics;
using Google.OrTools.Sat;

namespace ClassPilot.Api.Features.SchedulingJobs.Worker;

public static class SchedulingSolver
{
    private const int ObjectiveScale = 120;

    public static SolveResult Solve(SchedulingProblem problem, CancellationToken cancellationToken, bool optimize = true)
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
                if (!optimize) continue;
                var penalty = CandidatePenalty(problem, meeting, meetingCandidates[candidateIndex], baseline.GetValueOrDefault((meeting.AssignmentUuid, meeting.MeetingIndex)));
                if (penalty != 0) objective.Add(penalty * variable);
            }
            model.AddExactlyOne(meetingVariables);
        }

        AddCollisionConstraints(model, variables, meetings, candidates);
        AddTeacherLoadConstraints(model, variables, meetings, candidates, problem);
        var occupancy = AddResourceOccupancy(model, variables, meetings, candidates, problem);
        AddConsecutiveConstraints(model, occupancy, problem);
        if (optimize)
        {
            AddGapPenalties(model, objective, occupancy, problem);
            AddRoomTransferPenalties(model, objective, variables, meetings, candidates, problem);
            AddDistributionPenalties(model, objective, variables, meetings, candidates, problem);
            model.Minimize(LinearExpr.Sum(objective));
        }

        var remaining = problem.TimeLimitMs - stopwatch.ElapsedMilliseconds;
        if (remaining <= 0 || cancellationToken.IsCancellationRequested)
            return new("timed_out", [], stopwatch.ElapsedMilliseconds, 0, null);

        using var solver = new CpSolver();
        solver.StringParameters = $"max_time_in_seconds:{remaining / 1000.0:R} random_seed:{Math.Abs((long)problem.Seed) % 2_147_483_647} num_search_workers:1";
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
        return new("feasible", entries, elapsed, branches, optimize ? solver.ObjectiveValue / ObjectiveScale : null);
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
        var bookings = new Dictionary<(string Kind, Guid Uuid, int Day), List<IntervalVar>>();
        for (var meetingIndex = 0; meetingIndex < meetings.Count; meetingIndex++)
        {
            var meeting = meetings[meetingIndex];
            var options = candidates[(meeting.AssignmentUuid, meeting.MeetingIndex)];
            for (var candidateIndex = 0; candidateIndex < options.Count; candidateIndex++)
            {
                var candidate = options[candidateIndex];
                var interval = model.NewOptionalFixedSizeIntervalVar(candidate.StartMinute,
                    candidate.EndMinute - candidate.StartMinute, variables[(meetingIndex, candidateIndex)],
                    $"placement_{meetingIndex}_{candidateIndex}");
                var resources = meeting.SectionResourceUuids.Select(uuid => (Kind: "section", Uuid: uuid))
                    .Append((Kind: "teacher", Uuid: meeting.TeacherUuid)).Append((Kind: "room", Uuid: candidate.RoomUuid));
                foreach (var resource in resources)
                {
                    var key = (resource.Kind, resource.Uuid, candidate.Day);
                    if (!bookings.TryGetValue(key, out var intervals)) bookings[key] = intervals = [];
                    intervals.Add(interval);
                }
            }
        }
        foreach (var intervals in bookings.Values)
        {
            if (intervals.Count > 1) model.AddNoOverlap(intervals);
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
        foreach (var teacherDay in occupancy.Where(item => item.Key.Kind == "teacher")
            .GroupBy(item => (item.Key.ResourceUuid, item.Key.Day)))
        {
            var runLengths = new Dictionary<int, IntVar>();
            foreach (var periods in teacherDay.GroupBy(item => item.Key.End).OrderBy(group => group.Key))
            {
                var runLength = model.NewIntVar(0, problem.Policy.MaxConsecutivePeriods,
                    $"consecutive_{teacherDay.Key.ResourceUuid}_{teacherDay.Key.Day}_{periods.Key}");
                foreach (var period in periods)
                {
                    var previous = runLengths.GetValueOrDefault(period.Key.Start);
                    model.Add(previous is null ? runLength == 1 : runLength == previous + 1)
                        .OnlyEnforceIf(period.Value);
                }
                model.Add(runLength == 0).OnlyEnforceIf(periods.Select(period => period.Value.Not()).ToArray());
                runLengths[periods.Key] = runLength;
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
        if (entries.Count != meetings.Count || entries.Any(entry =>
            !candidates.ContainsKey((entry.AssignmentUuid, entry.MeetingIndex))))
            throw new SchedulingContractException("Solver result contains an unknown or missing meeting.");
        SchedulingResultValidator.Validate(problem, entries.Select(entry => new SchedulingResultValidator.Placement(
            entry.AssignmentUuid, entry.MeetingIndex, entry.RoomUuid, entry.TimeSlotUuid, entry.IsLocked,
            entry.TimeSlotUuids)).ToArray(), requireComplete: true);
    }
}
