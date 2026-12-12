import { describe, expect, it } from 'vitest';
import {
  blockingConflictReasonLabel,
  findBlockingEntryReasons,
  findBlockingEntryUuids,
  type ConflictGridEntry,
} from './scheduleConflictHighlight';

const movingEntry: ConflictGridEntry = {
  entry_uuid: '10000000-0000-4000-8000-000000000001',
  teacher_uuid: '20000000-0000-4000-8000-000000000001',
  target_uuid: '30000000-0000-4000-8000-000000000001',
  room_uuid: '40000000-0000-4000-8000-000000000001',
  day_of_week: 1,
  starts_at_minute: 420,
  ends_at_minute: 480,
};

function candidate(overrides: Partial<ConflictGridEntry> = {}): ConflictGridEntry {
  return {
    entry_uuid: '10000000-0000-4000-8000-000000000002',
    teacher_uuid: movingEntry.teacher_uuid,
    target_uuid: '30000000-0000-4000-8000-000000000002',
    room_uuid: '40000000-0000-4000-8000-000000000002',
    day_of_week: 2,
    starts_at_minute: 480,
    ends_at_minute: 540,
    ...overrides,
  };
}

describe('findBlockingEntryUuids', () => {
  it('uses the backend-provided public entry UUID when available', () => {
    const blocker = candidate();
    expect(
      findBlockingEntryUuids({
        entries: [movingEntry, blocker],
        movingEntry,
        selectedSlot: { day_of_week: 6, starts_at_minute: 900 },
        selectedRoomUuid: movingEntry.room_uuid,
        conflict: { kind: 'teacher', conflictingEntryUuid: blocker.entry_uuid },
      }),
    ).toEqual([blocker.entry_uuid]);
  });

  it('keeps the specific reason for each blocking meeting', () => {
    const teacherBlocker = candidate({
      entry_uuid: '10000000-0000-4000-8000-000000000004',
      target_uuid: 'different-target',
    });
    const sectionBlocker = candidate({
      entry_uuid: '10000000-0000-4000-8000-000000000005',
      teacher_uuid: 'different-teacher',
      target_uuid: movingEntry.target_uuid,
      room_uuid: 'different-room',
    });

    const reasons = findBlockingEntryReasons({
      entries: [movingEntry, teacherBlocker, sectionBlocker],
      movingEntry,
      selectedSlot: { day_of_week: 2, starts_at_minute: 480 },
      selectedRoomUuid: 'different-room',
      conflict: null,
    });

    expect(reasons).toEqual({
      [teacherBlocker.entry_uuid]: ['teacher'],
      [sectionBlocker.entry_uuid]: ['room', 'target'],
    });
    expect(blockingConflictReasonLabel(reasons[teacherBlocker.entry_uuid] ?? [])).toBe(
      'Teacher conflict',
    );
    expect(blockingConflictReasonLabel(reasons[sectionBlocker.entry_uuid] ?? [])).toBe(
      'Room conflict + Section or learning-group conflict',
    );
  });

  it('finds the overlapping teacher meeting when conflict metadata has no entry UUID', () => {
    const blocker = candidate();
    const adjacent = candidate({
      entry_uuid: '10000000-0000-4000-8000-000000000003',
      starts_at_minute: 540,
      ends_at_minute: 600,
    });
    expect(
      findBlockingEntryUuids({
        entries: [movingEntry, blocker, adjacent],
        movingEntry,
        selectedSlot: { day_of_week: 2, starts_at_minute: 480 },
        selectedRoomUuid: movingEntry.room_uuid,
        conflict: { kind: 'teacher', conflictingEntryUuid: null },
      }),
    ).toEqual([blocker.entry_uuid]);
  });

  it('matches the selected room rather than the moving entry’s previous room', () => {
    const selectedRoomUuid = '40000000-0000-4000-8000-000000000009';
    const blocker = candidate({ room_uuid: selectedRoomUuid, teacher_uuid: 'other-teacher' });
    expect(
      findBlockingEntryUuids({
        entries: [movingEntry, blocker],
        movingEntry,
        selectedSlot: { day_of_week: 2, starts_at_minute: 480 },
        selectedRoomUuid,
        conflict: { kind: 'room', conflictingEntryUuid: null },
      }),
    ).toEqual([blocker.entry_uuid]);
  });

  it('finds visible hard-resource conflicts when the backend returns no metadata', () => {
    const blocker = candidate({
      teacher_uuid: 'different-teacher',
      target_uuid: 'different-target',
      room_uuid: movingEntry.room_uuid,
    });
    expect(
      findBlockingEntryUuids({
        entries: [movingEntry, blocker],
        movingEntry,
        selectedSlot: { day_of_week: 2, starts_at_minute: 480 },
        selectedRoomUuid: movingEntry.room_uuid,
        conflict: null,
      }),
    ).toEqual([blocker.entry_uuid]);
  });

  it('does not mark unrelated or half-open adjacent meetings for a generic failure', () => {
    const unrelated = candidate({
      teacher_uuid: 'different-teacher',
      target_uuid: 'different-target',
      room_uuid: 'different-room',
    });
    const adjacent = candidate({
      entry_uuid: '10000000-0000-4000-8000-000000000003',
      starts_at_minute: 540,
      ends_at_minute: 600,
    });
    expect(
      findBlockingEntryUuids({
        entries: [movingEntry, unrelated, adjacent],
        movingEntry,
        selectedSlot: { day_of_week: 2, starts_at_minute: 480 },
        selectedRoomUuid: movingEntry.room_uuid,
        conflict: null,
      }),
    ).toEqual([]);
  });
});
