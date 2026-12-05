import { overlaps } from '../constraints/time';
import type { ScheduleEntry, SchedulingDiagnostic, SchedulingProblem } from '../domain/types';
import { expandMeetings } from '../normalization/normalizeProblem';
import { buildCandidatesForMeeting, candidateMatchesEntry } from '../candidates/buildCandidates';
import { validateProblem } from './problemValidator';

function sameUuidList(left: string[], right: string[]): boolean {
  return left.length === right.length && left.every((uuid, index) => uuid === right[index]);
}

export function validateScheduleResult(
  problem: SchedulingProblem,
  entries: ScheduleEntry[],
): SchedulingDiagnostic[] {
  const diagnostics: SchedulingDiagnostic[] = [...validateProblem(problem).diagnostics];
  const meetings = expandMeetings(problem);
  const meetingByKey = new Map(meetings.map((meeting) => [meeting.key, meeting]));
  const candidateMap = new Map(
    meetings.map((meeting) => [meeting.key, buildCandidatesForMeeting(problem, meeting)]),
  );
  const lockedByKey = new Map(
    problem.locked_entries.map((entry) => [
      `${entry.assignment_uuid}:${entry.meeting_index}`,
      entry,
    ]),
  );
  const seenMeetingKeys = new Set<string>();

  for (const entry of entries) {
    const key = `${entry.assignment_uuid}:${entry.meeting_index}`;
    const meeting = meetingByKey.get(key);
    if (seenMeetingKeys.has(key)) {
      diagnostics.push({
        code: 'duplicate_meeting',
        severity: 'error',
        message: 'A schedule result contains the same assignment meeting more than once.',
        entity_uuids: [entry.assignment_uuid],
        meeting_key: key,
      });
      continue;
    }
    seenMeetingKeys.add(key);

    if (
      !meeting ||
      meeting.teacher_uuid !== entry.teacher_uuid ||
      meeting.subject_uuid !== entry.subject_uuid ||
      meeting.section_uuid !== entry.section_uuid ||
      !sameUuidList(meeting.section_resource_uuids, entry.section_resource_uuids) ||
      !(candidateMap.get(key) ?? []).some((candidate) => candidateMatchesEntry(candidate, entry))
    ) {
      diagnostics.push({
        code: 'invalid_candidate',
        severity: 'error',
        message: 'A schedule result contains an invalid assignment, room, or time placement.',
        entity_uuids: [entry.assignment_uuid, entry.room_uuid, entry.time_slot_uuid],
        meeting_key: key,
      });
      continue;
    }

    const locked = lockedByKey.get(key);
    const lockPlacementChanged =
      locked &&
      (locked.room_uuid !== entry.room_uuid || locked.time_slot_uuid !== entry.time_slot_uuid);
    const expectedLockState = locked?.persisted_is_locked ?? false;
    if (lockPlacementChanged || entry.is_locked !== expectedLockState) {
      diagnostics.push({
        code: 'locked_entry_changed',
        severity: 'error',
        message:
          'A schedule result changed a required locked placement or its persisted lock state.',
        entity_uuids: [entry.assignment_uuid, ...(locked ? [locked.uuid] : [])],
        meeting_key: key,
      });
    }
  }

  for (const meeting of meetings) {
    if (seenMeetingKeys.has(meeting.key)) continue;
    diagnostics.push({
      code: 'incomplete_schedule',
      severity: 'error',
      message: `The required meeting ${meeting.meeting_index + 1} for ${meeting.subject_name} is missing.`,
      entity_uuids: [meeting.assignment_uuid],
      meeting_key: meeting.key,
    });
  }

  for (let leftIndex = 0; leftIndex < entries.length; leftIndex += 1) {
    const left = entries[leftIndex];
    if (!left) continue;
    for (let rightIndex = leftIndex + 1; rightIndex < entries.length; rightIndex += 1) {
      const right = entries[rightIndex];
      if (!right || left.day !== right.day || !overlaps(left, right)) continue;
      const entityUuids = [left.assignment_uuid, right.assignment_uuid];
      if (left.teacher_uuid === right.teacher_uuid)
        diagnostics.push({
          code: 'teacher_conflict',
          severity: 'error',
          message: 'A teacher has overlapping schedule entries.',
          entity_uuids: [...entityUuids, left.teacher_uuid],
        });
      const overlappingSections = left.section_resource_uuids.filter((uuid) =>
        right.section_resource_uuids.includes(uuid),
      );
      if (overlappingSections.length)
        diagnostics.push({
          code: 'section_conflict',
          severity: 'error',
          message: 'A section has overlapping schedule entries.',
          entity_uuids: [...entityUuids, ...overlappingSections],
        });
      if (left.room_uuid === right.room_uuid)
        diagnostics.push({
          code: 'room_conflict',
          severity: 'error',
          message: 'A room has overlapping schedule entries.',
          entity_uuids: [...entityUuids, left.room_uuid],
        });
    }
  }

  for (const teacher of problem.teachers) {
    const teacherEntries = entries.filter((entry) => entry.teacher_uuid === teacher.uuid);
    const weeklyMinutes = teacherEntries.reduce(
      (total, entry) => total + entry.end_minute - entry.start_minute,
      0,
    );
    if (weeklyMinutes > teacher.max_weekly_minutes)
      diagnostics.push({
        code: 'teaching_load',
        severity: 'error',
        message: `${teacher.display_name} exceeds the weekly teaching limit.`,
        entity_uuids: [teacher.uuid],
      });

    for (const day of [1, 2, 3, 4, 5, 6] as const) {
      const dayEntries = teacherEntries
        .filter((entry) => entry.day === day)
        .sort((left, right) => left.start_minute - right.start_minute);
      const dailyMinutes = dayEntries.reduce(
        (total, entry) => total + entry.end_minute - entry.start_minute,
        0,
      );
      if (dailyMinutes > teacher.max_daily_minutes)
        diagnostics.push({
          code: 'teaching_load',
          severity: 'error',
          message: `${teacher.display_name} exceeds the daily teaching limit on day ${day}.`,
          entity_uuids: [teacher.uuid],
        });

      let consecutive = 0;
      let previousEnd: number | null = null;
      for (const entry of dayEntries) {
        const periodCount = entry.time_slot_uuids.length;
        consecutive = previousEnd === entry.start_minute ? consecutive + periodCount : periodCount;
        if (consecutive > problem.policy.max_consecutive_periods) {
          diagnostics.push({
            code: 'consecutive_teaching_limit',
            severity: 'error',
            message: `${teacher.display_name} exceeds the ${problem.policy.max_consecutive_periods}-period consecutive teaching limit on day ${day}.`,
            entity_uuids: [teacher.uuid],
          });
          break;
        }
        previousEnd = entry.end_minute;
      }
    }
  }

  if (entries.length !== meetings.length)
    diagnostics.push({
      code: 'incomplete_schedule',
      severity: 'error',
      message: `Expected ${meetings.length} meetings but received ${entries.length}.`,
      entity_uuids: [],
    });
  return diagnostics;
}
