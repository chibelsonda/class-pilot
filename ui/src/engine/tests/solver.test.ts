import { describe, expect, it } from 'vitest';
import { syntheticProblem } from '@/features/scheduler/fixtures/syntheticProblem';
import { solveSchedule } from '../solvers/backtrackingSolver';
import { validateScheduleResult } from '../validators/resultValidator';

describe('backtracking scheduler', () => {
  it('generates a complete deterministic conflict-free schedule', () => {
    const first = solveSchedule(syntheticProblem);
    const second = solveSchedule(syntheticProblem);

    expect(first.status).toBe('feasible');
    expect(first.assigned).toBe(first.total);
    expect(first.entries).toEqual(second.entries);
    expect(validateScheduleResult(syntheticProblem, first.entries)).toEqual([]);
  });

  it('schedules the three additional classes with distinct resources', () => {
    const additionalAssignments = syntheticProblem.assignments.slice(-3);
    const result = solveSchedule(syntheticProblem);
    const additionalAssignmentUuids = new Set(additionalAssignments.map(({ uuid }) => uuid));
    const additionalEntries = result.entries.filter(({ assignment_uuid }) =>
      additionalAssignmentUuids.has(assignment_uuid),
    );

    expect(additionalAssignments.map(({ subject_name }) => subject_name)).toEqual([
      'English 7',
      'Filipino 8',
      'MAPEH 9',
    ]);
    expect(new Set(additionalAssignments.map(({ teacher_uuid }) => teacher_uuid)).size).toBe(3);
    expect(new Set(additionalAssignments.map(({ subject_uuid }) => subject_uuid)).size).toBe(3);
    expect(new Set(additionalAssignments.map(({ section_uuid }) => section_uuid)).size).toBe(3);
    expect(
      new Set(additionalAssignments.map(({ preferred_room_uuid }) => preferred_room_uuid)).size,
    ).toBe(3);
    expect(additionalEntries).toHaveLength(15);
    for (const assignment of additionalAssignments) {
      const scheduledDays = result.entries
        .filter(({ assignment_uuid }) => assignment_uuid === assignment.uuid)
        .map(({ day }) => day)
        .sort();
      expect(scheduledDays).toEqual([1, 2, 3, 4, 5]);
    }
    expect(validateScheduleResult(syntheticProblem, result.entries)).toEqual([]);
  });

  it('places the fixture classes at 8:15 AM and 2:15 PM on every weekday', () => {
    const result = solveSchedule(syntheticProblem);
    const english = syntheticProblem.assignments.find(
      ({ subject_name }) => subject_name === 'English 7',
    );
    const mapeh = syntheticProblem.assignments.find(
      ({ subject_name }) => subject_name === 'MAPEH 9',
    );

    expect(english).toBeDefined();
    expect(mapeh).toBeDefined();
    expect(
      result.entries
        .filter(
          ({ assignment_uuid, start_minute, end_minute }) =>
            assignment_uuid === english?.uuid && start_minute === 495 && end_minute === 555,
        )
        .map(({ day }) => day)
        .sort(),
    ).toEqual([1, 2, 3, 4, 5]);
    expect(
      result.entries
        .filter(
          ({ assignment_uuid, start_minute, end_minute }) =>
            assignment_uuid === mapeh?.uuid && start_minute === 855 && end_minute === 915,
        )
        .map(({ day }) => day)
        .sort(),
    ).toEqual([1, 2, 3, 4, 5]);
  });

  it('reports an unqualified teacher as infeasible', () => {
    const invalid = structuredClone(syntheticProblem);
    invalid.teachers[0]!.qualified_subject_uuids = [];
    const result = solveSchedule(invalid);

    expect(result.status).toBe('infeasible');
    expect(result.diagnostics.some((item) => item.code === 'teacher_unqualified')).toBe(true);
  });

  it('does not claim cancellation is infeasibility', () => {
    const result = solveSchedule(syntheticProblem, { isCancelled: () => true });
    expect(result.status).toBe('cancelled');
  });

  it('detects collisions across learning-group member sections', () => {
    const result = solveSchedule(syntheticProblem);
    const left = structuredClone(
      result.entries.find((entry) => entry.assignment_uuid.endsWith('1'))!,
    );
    const right = structuredClone(
      result.entries.find((entry) => entry.assignment_uuid.endsWith('4'))!,
    );
    right.day = left.day;
    right.start_minute = left.start_minute;
    right.end_minute = left.end_minute;
    right.section_resource_uuids = [...left.section_resource_uuids];

    const diagnostics = validateScheduleResult(syntheticProblem, [left, right]);
    expect(diagnostics.some((item) => item.code === 'section_conflict')).toBe(true);
  });

  it('honors preferred teaching periods when their policy weight is highest', () => {
    const preferred = structuredClone(syntheticProblem);
    preferred.locked_entries = [];
    preferred.assignments = [{ ...preferred.assignments[0]!, meetings_per_week: 1 }];
    preferred.teachers = [preferred.teachers[0]!];
    preferred.teachers[0]!.preferred_availability = [
      { day: 1, start_minute: 450, end_minute: 510 },
    ];
    preferred.rooms = [preferred.rooms[0]!];
    preferred.time_slots = preferred.time_slots.filter(
      (slot) => slot.day === 1 && slot.start_minute < 570,
    );
    preferred.assignments[0]!.allowed_time_slot_uuids = preferred.time_slots.map(
      (slot) => slot.uuid,
    );
    preferred.policy = {
      ...preferred.policy,
      minimize_teacher_gaps_weight: 0,
      minimize_section_gaps_weight: 0,
      distribute_subjects_weight: 0,
      minimize_room_transfers_weight: 0,
      preferred_periods_weight: 100,
      reduce_consecutive_weight: 0,
      designated_rooms_weight: 0,
      balance_early_late_weight: 0,
      preserve_existing_weight: 0,
    };
    const result = solveSchedule(preferred);

    expect(result.status).toBe('feasible');
    expect(result.entries[0]).toMatchObject({ day: 1, start_minute: 450, end_minute: 510 });
  });

  it('independently rejects excessive consecutive teaching periods', () => {
    const problem = structuredClone(syntheticProblem);
    problem.policy.max_consecutive_periods = 1;
    const result = solveSchedule(syntheticProblem);
    const teacherEntries = result.entries
      .filter((entry) => entry.teacher_uuid === problem.teachers[0]!.uuid)
      .slice(0, 2)
      .map((entry, index) => ({
        ...entry,
        day: 1 as const,
        start_minute: 450 + index * 60,
        end_minute: 510 + index * 60,
      }));

    const diagnostics = validateScheduleResult(problem, teacherEntries);
    expect(diagnostics.some((item) => item.code === 'consecutive_teaching_limit')).toBe(true);
  });

  it('places a required multi-period meeting into one adjacent slot block', () => {
    const problem = structuredClone(syntheticProblem);
    problem.locked_entries = [];
    problem.assignments = [
      {
        ...problem.assignments[0]!,
        meetings_per_week: 1,
        meeting_duration_minutes: 120,
        consecutive_periods: 2,
      },
    ];
    problem.teachers = [problem.teachers[0]!];
    problem.rooms = [problem.rooms[0]!];
    const result = solveSchedule(problem);

    expect(result.status).toBe('feasible');
    expect(result.entries[0]!.time_slot_uuids).toHaveLength(2);
    expect(result.entries[0]!.end_minute - result.entries[0]!.start_minute).toBe(120);
  });

  it('accepts a multi-period meeting covered by adjacent room availability windows', () => {
    const problem = structuredClone(syntheticProblem);
    problem.locked_entries = [];
    problem.assignments = [
      {
        ...problem.assignments[0]!,
        meetings_per_week: 1,
        meeting_duration_minutes: 120,
        consecutive_periods: 2,
      },
    ];
    problem.teachers = [problem.teachers[0]!];
    problem.rooms = [problem.rooms[0]!];
    const adjacentWindows = problem.time_slots
      .filter((slot) => slot.day === 1 && slot.start_minute < 570)
      .map((slot) => ({
        day: slot.day,
        start_minute: slot.start_minute,
        end_minute: slot.end_minute,
      }));
    problem.teachers[0]!.availability = [{ day: 1, start_minute: 450, end_minute: 570 }];
    problem.rooms[0]!.availability = adjacentWindows;
    problem.assignments[0]!.allowed_time_slot_uuids = problem.time_slots
      .filter((slot) => slot.day === 1)
      .map((slot) => slot.uuid);

    const result = solveSchedule(problem);

    expect(result.status).toBe('feasible');
    expect(validateScheduleResult(problem, result.entries)).toEqual([]);
  });

  it('independently rejects a result with an invalid room candidate', () => {
    const result = solveSchedule(syntheticProblem);
    const tampered = structuredClone(result.entries);
    tampered[0]!.room_uuid = syntheticProblem.rooms[1]!.uuid;

    const diagnostics = validateScheduleResult(syntheticProblem, tampered);

    expect(diagnostics.some((item) => item.code === 'invalid_candidate')).toBe(true);
  });

  it('independently rejects duplicate and missing assignment meetings', () => {
    const result = solveSchedule(syntheticProblem);
    const tampered = structuredClone(result.entries);
    tampered[1] = structuredClone(tampered[0]!);

    const diagnostics = validateScheduleResult(syntheticProblem, tampered);

    expect(diagnostics.some((item) => item.code === 'duplicate_meeting')).toBe(true);
    expect(
      diagnostics.some((item) => item.code === 'incomplete_schedule' && Boolean(item.meeting_key)),
    ).toBe(true);
  });

  it('independently rejects a changed persisted lock state', () => {
    const initial = solveSchedule(syntheticProblem);
    const lockedEntry = initial.entries[0]!;
    const problem = structuredClone(syntheticProblem);
    problem.locked_entries = [
      {
        uuid: '90000000-0000-4000-8000-000000000001',
        assignment_uuid: lockedEntry.assignment_uuid,
        meeting_index: lockedEntry.meeting_index,
        time_slot_uuid: lockedEntry.time_slot_uuid,
        room_uuid: lockedEntry.room_uuid,
        is_locked: true,
        persisted_is_locked: true,
      },
    ];
    const result = solveSchedule(problem);
    const tampered = structuredClone(result.entries);
    const lockedResult = tampered.find(
      (entry) =>
        entry.assignment_uuid === lockedEntry.assignment_uuid &&
        entry.meeting_index === lockedEntry.meeting_index,
    );
    if (!lockedResult) throw new Error('Expected the locked synthetic meeting.');
    lockedResult.is_locked = false;

    const diagnostics = validateScheduleResult(problem, tampered);

    expect(diagnostics.some((item) => item.code === 'locked_entry_changed')).toBe(true);
  });
});
