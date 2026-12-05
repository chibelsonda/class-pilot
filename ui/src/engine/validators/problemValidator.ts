import type { SchedulingDiagnostic, SchedulingProblem } from '../domain/types';
import { schedulingProblemSchema } from '../domain/schema';
import { buildTimeSlotBlocks } from '../candidates/timeSlotBlocks';
import { contains, isRangeCoveredByWindows } from '../constraints/time';

export function validateProblem(input: unknown): {
  problem: SchedulingProblem | null;
  diagnostics: SchedulingDiagnostic[];
} {
  const parsed = schedulingProblemSchema.safeParse(input);
  if (!parsed.success) {
    return {
      problem: null,
      diagnostics: parsed.error.issues.map((issue) => ({
        code: 'invalid_time_range',
        severity: 'error',
        message: `${issue.path.join('.') || 'input'}: ${issue.message}`,
        entity_uuids: [],
      })),
    };
  }

  const problem = parsed.data;
  const diagnostics: SchedulingDiagnostic[] = [];
  const teachers = new Map(problem.teachers.map((teacher) => [teacher.uuid, teacher]));
  const rooms = new Map(problem.rooms.map((room) => [room.uuid, room]));
  const slots = new Map(problem.time_slots.map((slot) => [slot.uuid, slot]));
  const assignments = new Map(
    problem.assignments.map((assignment) => [assignment.uuid, assignment]),
  );

  const duplicateUuids = <T extends { uuid: string }>(items: T[]): string[] => {
    const seen = new Set<string>();
    const duplicates = new Set<string>();
    for (const item of items) {
      if (seen.has(item.uuid)) duplicates.add(item.uuid);
      seen.add(item.uuid);
    }
    return [...duplicates];
  };
  for (const [label, items] of [
    ['teacher', problem.teachers],
    ['room', problem.rooms],
    ['time slot', problem.time_slots],
    ['assignment', problem.assignments],
    ['locked entry', problem.locked_entries],
  ] as const) {
    for (const uuid of duplicateUuids(items)) {
      diagnostics.push({
        code: 'missing_resource',
        severity: 'error',
        message: `The scheduling problem contains a duplicate ${label} UUID.`,
        entity_uuids: [uuid],
      });
    }
  }

  for (const teacher of problem.teachers) {
    if (teacher.max_weekly_minutes < teacher.max_daily_minutes) {
      diagnostics.push({
        code: 'teaching_load',
        severity: 'error',
        message: `${teacher.display_name} has a weekly limit below the daily limit.`,
        entity_uuids: [teacher.uuid],
      });
    }
  }

  for (const assignment of problem.assignments) {
    const teacher = teachers.get(assignment.teacher_uuid);
    if (!teacher) {
      diagnostics.push({
        code: 'missing_resource',
        severity: 'error',
        message: `Teacher is missing for ${assignment.subject_name}.`,
        entity_uuids: [assignment.uuid, assignment.teacher_uuid],
      });
    } else if (!teacher.qualified_subject_uuids.includes(assignment.subject_uuid)) {
      diagnostics.push({
        code: 'teacher_unqualified',
        severity: 'error',
        message: `${teacher.display_name} is not qualified for ${assignment.subject_name}.`,
        entity_uuids: [assignment.uuid, teacher.uuid, assignment.subject_uuid],
      });
    }

    const missingAllowedSlot = assignment.allowed_time_slot_uuids.find((uuid) => !slots.has(uuid));
    if (missingAllowedSlot) {
      diagnostics.push({
        code: 'missing_resource',
        severity: 'error',
        message: `${assignment.subject_name} references a missing allowed time slot.`,
        entity_uuids: [assignment.uuid, missingAllowedSlot],
      });
    }
    if (assignment.preferred_room_uuid && !rooms.has(assignment.preferred_room_uuid)) {
      diagnostics.push({
        code: 'missing_resource',
        severity: 'error',
        message: `${assignment.subject_name} references a missing preferred room.`,
        entity_uuids: [assignment.uuid, assignment.preferred_room_uuid],
      });
    }

    const possible = buildTimeSlotBlocks(
      problem.time_slots,
      assignment.allowed_time_slot_uuids,
      assignment.consecutive_periods,
      assignment.meeting_duration_minutes,
    ).some((block) => {
      if (!teacher) return false;
      const range = { start_minute: block.start_minute, end_minute: block.end_minute };
      if (
        !teacher.availability.some((window) => window.day === block.day && contains(window, range))
      )
        return false;
      return problem.rooms.some(
        (room) =>
          room.capacity >= assignment.student_count &&
          (!assignment.required_room_type ||
            room.room_type.toLocaleLowerCase() ===
              assignment.required_room_type.toLocaleLowerCase()) &&
          isRangeCoveredByWindows(block.day, range, room.availability),
      );
    });
    if (!possible) {
      diagnostics.push({
        code: 'no_candidate',
        severity: 'error',
        message: `No valid time and room combination exists for ${assignment.subject_name} — ${assignment.section_name}.`,
        entity_uuids: [assignment.uuid],
      });
    }
  }

  for (const locked of problem.locked_entries) {
    const assignment = assignments.get(locked.assignment_uuid);
    if (!assignment || !slots.has(locked.time_slot_uuid) || !rooms.has(locked.room_uuid)) {
      diagnostics.push({
        code: 'missing_resource',
        severity: 'error',
        message: 'A locked entry references a missing assignment, room, or time slot.',
        entity_uuids: [
          locked.uuid,
          locked.assignment_uuid,
          locked.time_slot_uuid,
          locked.room_uuid,
        ],
      });
    } else if (locked.meeting_index >= assignment.meetings_per_week) {
      diagnostics.push({
        code: 'missing_resource',
        severity: 'error',
        message: 'A locked entry has an invalid meeting index.',
        entity_uuids: [locked.uuid, assignment.uuid],
      });
    }
  }

  const lockedMeetingKeys = new Set<string>();
  for (const locked of problem.locked_entries) {
    const key = `${locked.assignment_uuid}:${locked.meeting_index}`;
    if (lockedMeetingKeys.has(key)) {
      diagnostics.push({
        code: 'duplicate_meeting',
        severity: 'error',
        message: 'Multiple locked entries reference the same assignment meeting.',
        entity_uuids: [locked.assignment_uuid, locked.uuid],
        meeting_key: key,
      });
    }
    lockedMeetingKeys.add(key);
  }

  return { problem, diagnostics };
}
