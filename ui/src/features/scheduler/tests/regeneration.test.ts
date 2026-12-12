import { describe, expect, it } from 'vitest';
import type { ScheduleEntryApiRow } from '@/shared/types/database';
import { syntheticProblem } from '../fixtures/syntheticProblem';
import { generationSettingsSchema } from '../schemas/generation';
import { applyRegenerationBaseline } from '../services/regeneration';

const BASE_VERSION = '80000000-0000-4000-8000-000000000001';

function fixtureWithoutLocks() {
  const problem = structuredClone(syntheticProblem);
  problem.locked_entries = [];
  return problem;
}

function baselineEntry(overrides: Partial<ScheduleEntryApiRow> = {}): ScheduleEntryApiRow {
  return {
    entry_uuid: '90000000-0000-4000-8000-000000000001',
    assignment_uuid: '70000000-0000-4000-8000-000000000001',
    meeting_index: 0,
    teacher_uuid: '30000000-0000-4000-8000-000000000001',
    teacher_name: 'Alex Santos',
    subject_uuid: '20000000-0000-4000-8000-000000000001',
    subject_code: 'MATH7',
    subject_name: 'Mathematics 7',
    target_uuid: '40000000-0000-4000-8000-000000000001',
    target_name: '7 Rizal',
    room_uuid: '50000000-0000-4000-8000-000000000001',
    room_name: 'Room 201',
    time_slot_uuid: '60000000-0000-4000-8100-000000000001',
    day_of_week: 1,
    starts_at_minute: 450,
    ends_at_minute: 510,
    is_locked: false,
    ...overrides,
  };
}

describe('partial schedule regeneration', () => {
  it('preserves entries outside a teacher scope without permanently locking them', () => {
    const selectedTeacher = syntheticProblem.teachers[0]!.uuid;
    const otherTeacher = syntheticProblem.teachers[1]!.uuid;
    const entries = [
      baselineEntry(),
      baselineEntry({
        entry_uuid: '90000000-0000-4000-8000-000000000002',
        assignment_uuid: '70000000-0000-4000-8000-000000000003',
        teacher_uuid: otherTeacher,
        teacher_name: 'Mika Reyes',
      }),
    ];
    const settings = generationSettingsSchema.parse({
      seed: 2026,
      time_limit_ms: 15000,
      base_schedule_version_uuid: BASE_VERSION,
      regeneration_scope: 'teacher',
      scope_resource_uuid: selectedTeacher,
    });

    const problem = applyRegenerationBaseline(fixtureWithoutLocks(), entries, settings);

    expect(problem.locked_entries).toHaveLength(1);
    expect(problem.locked_entries[0]).toMatchObject({
      assignment_uuid: '70000000-0000-4000-8000-000000000003',
      persisted_is_locked: false,
    });
  });

  it('always carries explicit locks into a full regeneration', () => {
    const settings = generationSettingsSchema.parse({
      seed: 2026,
      time_limit_ms: 15000,
      base_schedule_version_uuid: BASE_VERSION,
      regeneration_scope: 'full',
      scope_resource_uuid: null,
    });

    const problem = applyRegenerationBaseline(
      fixtureWithoutLocks(),
      [baselineEntry({ is_locked: true })],
      settings,
    );

    expect(problem.locked_entries[0]?.persisted_is_locked).toBe(true);
  });

  it('requires a baseline and resource for a scoped run', () => {
    const result = generationSettingsSchema.safeParse({
      seed: 2026,
      time_limit_ms: 15000,
      regeneration_scope: 'section',
      base_schedule_version_uuid: null,
      scope_resource_uuid: null,
    });

    expect(result.success).toBe(false);
  });
});
