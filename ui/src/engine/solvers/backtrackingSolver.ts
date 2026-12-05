import { overlaps } from '../constraints/time';
import { expandMeetings } from '../normalization/normalizeProblem';
import { validateProblem } from '../validators/problemValidator';
import { buildCandidatesForMeeting } from '../candidates/buildCandidates';
import type {
  Candidate,
  Meeting,
  ScheduleEntry,
  SchedulingDiagnostic,
  SchedulingProblem,
  SolverOptions,
  SolverProgress,
  SolverResult,
} from '../domain/types';

interface SearchState {
  entries: ScheduleEntry[];
  remaining: Meeting[];
}

function gapMinutes(entries: ScheduleEntry[]): number {
  const sorted = [...entries].sort((left, right) => left.start_minute - right.start_minute);
  return sorted.reduce((total, entry, index) => {
    const previous = sorted[index - 1];
    return previous ? total + Math.max(0, entry.start_minute - previous.end_minute) : total;
  }, 0);
}

function longestConsecutiveBlock(entries: ScheduleEntry[]): number {
  const sorted = [...entries].sort((left, right) => left.start_minute - right.start_minute);
  let longest = 0;
  let current = 0;
  let previousEnd: number | null = null;
  for (const entry of sorted) {
    const periodCount = entry.time_slot_uuids.length;
    current = previousEnd === entry.start_minute ? current + periodCount : periodCount;
    longest = Math.max(longest, current);
    previousEnd = entry.end_minute;
  }
  return longest;
}

function schedulePreferencePenalty(problem: SchedulingProblem, entries: ScheduleEntry[]): number {
  const policy = problem.policy;
  let penalty = 0;
  for (const teacher of problem.teachers) {
    for (const day of [1, 2, 3, 4, 5, 6] as const) {
      const dayEntries = entries.filter(
        (entry) => entry.teacher_uuid === teacher.uuid && entry.day === day,
      );
      penalty += (gapMinutes(dayEntries) / 60) * policy.minimize_teacher_gaps_weight;
      const consecutive = longestConsecutiveBlock(dayEntries);
      penalty += Math.max(0, consecutive - 2) * policy.reduce_consecutive_weight;
      const ordered = [...dayEntries].sort((left, right) => left.start_minute - right.start_minute);
      for (let index = 1; index < ordered.length; index += 1) {
        const previous = ordered[index - 1];
        const current = ordered[index];
        if (
          previous &&
          current &&
          previous.end_minute === current.start_minute &&
          previous.room_uuid !== current.room_uuid
        ) {
          penalty += policy.minimize_room_transfers_weight;
        }
      }
    }
  }

  const sectionUuids = new Set(entries.flatMap((entry) => entry.section_resource_uuids));
  for (const sectionUuid of sectionUuids) {
    for (const day of [1, 2, 3, 4, 5, 6] as const) {
      penalty +=
        (gapMinutes(
          entries.filter(
            (entry) => entry.day === day && entry.section_resource_uuids.includes(sectionUuid),
          ),
        ) /
          60) *
        policy.minimize_section_gaps_weight;
    }
  }

  for (const assignment of problem.assignments) {
    const assignmentEntries = entries.filter((entry) => entry.assignment_uuid === assignment.uuid);
    const meetingsByDay = new Map<number, number>();
    for (const entry of assignmentEntries) {
      meetingsByDay.set(entry.day, (meetingsByDay.get(entry.day) ?? 0) + 1);
      if (assignment.preferred_room_uuid && entry.room_uuid !== assignment.preferred_room_uuid) {
        penalty += policy.designated_rooms_weight;
      }
    }
    for (const count of meetingsByDay.values()) {
      penalty += Math.max(0, count - 1) * policy.distribute_subjects_weight;
    }
  }

  for (const entry of entries) {
    const teacher = problem.teachers.find((item) => item.uuid === entry.teacher_uuid);
    if (
      teacher?.preferred_availability.length &&
      !teacher.preferred_availability.some(
        (window) =>
          window.day === entry.day &&
          window.start_minute <= entry.start_minute &&
          entry.end_minute <= window.end_minute,
      )
    ) {
      penalty += policy.preferred_periods_weight;
    }

    const daySlots = problem.time_slots.filter(
      (slot) => slot.day === entry.day && slot.is_instructional,
    );
    const earliest = Math.min(...daySlots.map((slot) => slot.start_minute));
    const latest = Math.max(...daySlots.map((slot) => slot.end_minute));
    if (entry.start_minute === earliest || entry.end_minute === latest) {
      penalty += policy.balance_early_late_weight / 2;
    }
  }
  return penalty;
}

function compatible(
  problem: SchedulingProblem,
  meeting: Meeting,
  candidate: Candidate,
  entries: ScheduleEntry[],
): boolean {
  const range = { start_minute: candidate.start_minute, end_minute: candidate.end_minute };
  for (const entry of entries) {
    if (entry.day !== candidate.day || !overlaps(entry, range)) continue;
    if (
      entry.teacher_uuid === meeting.teacher_uuid ||
      entry.section_resource_uuids.some((uuid) => meeting.section_resource_uuids.includes(uuid)) ||
      entry.room_uuid === candidate.room_uuid
    )
      return false;
  }

  const teacher = problem.teachers.find((item) => item.uuid === meeting.teacher_uuid);
  if (!teacher) return false;
  const sameDayMinutes = entries
    .filter((entry) => entry.teacher_uuid === meeting.teacher_uuid && entry.day === candidate.day)
    .reduce((total, entry) => total + entry.end_minute - entry.start_minute, 0);
  const weeklyMinutes = entries
    .filter((entry) => entry.teacher_uuid === meeting.teacher_uuid)
    .reduce((total, entry) => total + entry.end_minute - entry.start_minute, 0);
  const proposedEntry = toEntry(meeting, candidate);
  const consecutiveEntries = [...entries, proposedEntry].filter(
    (entry) => entry.teacher_uuid === meeting.teacher_uuid && entry.day === candidate.day,
  );
  return (
    sameDayMinutes + meeting.duration_minutes <= teacher.max_daily_minutes &&
    weeklyMinutes + meeting.duration_minutes <= teacher.max_weekly_minutes &&
    longestConsecutiveBlock(consecutiveEntries) <= problem.policy.max_consecutive_periods
  );
}

function toEntry(meeting: Meeting, candidate: Candidate, isLocked = false): ScheduleEntry {
  return {
    assignment_uuid: meeting.assignment_uuid,
    meeting_index: meeting.meeting_index,
    teacher_uuid: meeting.teacher_uuid,
    subject_uuid: meeting.subject_uuid,
    section_uuid: meeting.section_uuid,
    section_resource_uuids: meeting.section_resource_uuids,
    room_uuid: candidate.room_uuid,
    time_slot_uuid: candidate.time_slot_uuid,
    time_slot_uuids: candidate.time_slot_uuids,
    day: candidate.day,
    start_minute: candidate.start_minute,
    end_minute: candidate.end_minute,
    is_locked: isLocked,
  };
}

export function solveSchedule(input: unknown, options: SolverOptions = {}): SolverResult {
  const now = options.now ?? (() => performance.now());
  const started = now();
  const validation = validateProblem(input);
  if (!validation.problem || validation.diagnostics.some((item) => item.severity === 'error')) {
    return {
      status: 'infeasible',
      assigned: 0,
      total: 0,
      explored_nodes: 0,
      elapsed_ms: now() - started,
      entries: [],
      diagnostics: validation.diagnostics,
      seed: validation.problem?.seed ?? 0,
    };
  }

  const problem = validation.problem;
  const meetings = expandMeetings(problem);
  const candidateMap = new Map(
    meetings.map((meeting) => [meeting.key, buildCandidatesForMeeting(problem, meeting)]),
  );
  const initialEntries: ScheduleEntry[] = [];
  const lockedKeys = new Set<string>();
  const diagnostics: SchedulingDiagnostic[] = [...validation.diagnostics];

  for (const locked of problem.locked_entries) {
    const meeting = meetings.find(
      (item) =>
        item.assignment_uuid === locked.assignment_uuid &&
        item.meeting_index === locked.meeting_index,
    );
    const slot = problem.time_slots.find((item) => item.uuid === locked.time_slot_uuid);
    if (!meeting || !slot) continue;
    const candidate = candidateMap
      .get(meeting.key)
      ?.find(
        (item) =>
          item.time_slot_uuid === locked.time_slot_uuid && item.room_uuid === locked.room_uuid,
      );
    if (!candidate || !compatible(problem, meeting, candidate, initialEntries)) {
      diagnostics.push({
        code: 'no_candidate',
        severity: 'error',
        message: `Locked entry ${locked.uuid} violates a mandatory constraint.`,
        entity_uuids: [locked.uuid, locked.assignment_uuid],
        meeting_key: meeting.key,
      });
      continue;
    }
    initialEntries.push(toEntry(meeting, candidate, locked.persisted_is_locked));
    lockedKeys.add(meeting.key);
  }

  if (diagnostics.some((item) => item.severity === 'error')) {
    return {
      status: 'infeasible',
      assigned: initialEntries.length,
      total: meetings.length,
      explored_nodes: 0,
      elapsed_ms: now() - started,
      entries: initialEntries,
      diagnostics,
      seed: problem.seed,
    };
  }

  const initialState: SearchState = {
    entries: initialEntries,
    remaining: meetings.filter((meeting) => !lockedKeys.has(meeting.key)),
  };
  let exploredNodes = 0;
  let best = [...initialEntries];
  let terminal: 'complete' | 'timeout' | 'cancelled' | null = null;

  const emit = (status: SolverProgress['status'], assigned: number): void =>
    options.onProgress?.({
      status,
      assigned,
      total: meetings.length,
      explored_nodes: exploredNodes,
      elapsed_ms: now() - started,
    });
  emit('running', initialEntries.length);

  function search(state: SearchState): boolean {
    if (options.isCancelled?.()) {
      terminal = 'cancelled';
      return false;
    }
    if (now() - started >= problem.time_limit_ms) {
      terminal = 'timeout';
      return false;
    }
    if (state.entries.length > best.length) {
      best = [...state.entries];
      emit('running', best.length);
    }
    if (state.remaining.length === 0) {
      best = [...state.entries];
      terminal = 'complete';
      return true;
    }

    let selected: Meeting | null = null;
    let selectedCandidates: Candidate[] = [];
    for (const meeting of state.remaining) {
      const valid = (candidateMap.get(meeting.key) ?? [])
        .filter((candidate) => compatible(problem, meeting, candidate, state.entries))
        .sort((left, right) => {
          const leftPenalty = schedulePreferencePenalty(problem, [
            ...state.entries,
            toEntry(meeting, left),
          ]);
          const rightPenalty = schedulePreferencePenalty(problem, [
            ...state.entries,
            toEntry(meeting, right),
          ]);
          return leftPenalty + left.score - (rightPenalty + right.score);
        });
      if (!selected || valid.length < selectedCandidates.length) {
        selected = meeting;
        selectedCandidates = valid;
      }
      if (valid.length === 0) break;
    }
    if (!selected || selectedCandidates.length === 0) return false;

    const nextRemaining = state.remaining.filter((meeting) => meeting.key !== selected?.key);
    for (const candidate of selectedCandidates) {
      exploredNodes += 1;
      if (
        search({
          entries: [...state.entries, toEntry(selected, candidate)],
          remaining: nextRemaining,
        })
      )
        return true;
      if (terminal === 'timeout' || terminal === 'cancelled') return false;
    }
    return false;
  }

  search(initialState);
  const complete = best.length === meetings.length;
  const status =
    terminal === 'cancelled'
      ? 'cancelled'
      : terminal === 'timeout'
        ? 'timeout'
        : complete
          ? 'feasible'
          : 'partial';
  if (!complete)
    diagnostics.push({
      code: 'incomplete_schedule',
      severity: 'warning',
      message: `${meetings.length - best.length} meeting(s) could not be scheduled within the search limits.`,
      entity_uuids: [],
    });
  const preferencePenalty = schedulePreferencePenalty(problem, best);
  if (complete && preferencePenalty > 0)
    diagnostics.push({
      code: 'soft_preference',
      severity: 'warning',
      message: `The schedule satisfies all hard constraints with a weighted preference penalty of ${Math.round(preferencePenalty)}. Review teacher/section gaps, preferred periods, room continuity, and subject distribution.`,
      entity_uuids: [],
    });
  return {
    status,
    assigned: best.length,
    total: meetings.length,
    explored_nodes: exploredNodes,
    elapsed_ms: now() - started,
    entries: best,
    diagnostics,
    seed: problem.seed,
  };
}
