import { describe, expect, it } from 'vitest';
import type { ScheduleEntryApiRow } from '@/shared/types/database';
import {
  filterScheduleEntries,
  parseScheduleViewKind,
  summarizeScheduleEntries,
} from './scheduleViews';

const entries: ScheduleEntryApiRow[] = [
  {
    entry_uuid: '10000000-0000-4000-8000-000000000001',
    assignment_uuid: '20000000-0000-4000-8000-000000000001',
    meeting_index: 1,
    teacher_uuid: '30000000-0000-4000-8000-000000000001',
    teacher_name: 'Alex Santos',
    subject_uuid: '40000000-0000-4000-8000-000000000001',
    subject_code: 'MATH7',
    subject_name: 'Mathematics',
    target_uuid: '50000000-0000-4000-8000-000000000001',
    target_name: 'Mars',
    room_uuid: '60000000-0000-4000-8000-000000000001',
    room_name: 'Room 1',
    time_slot_uuid: '70000000-0000-4000-8000-000000000001',
    day_of_week: 1,
    starts_at_minute: 420,
    ends_at_minute: 480,
    is_locked: false,
  },
  {
    entry_uuid: '10000000-0000-4000-8000-000000000002',
    assignment_uuid: '20000000-0000-4000-8000-000000000002',
    meeting_index: 1,
    teacher_uuid: '30000000-0000-4000-8000-000000000002',
    teacher_name: 'Bea Reyes',
    subject_uuid: '40000000-0000-4000-8000-000000000002',
    subject_code: 'ENG7',
    subject_name: 'English',
    target_uuid: '50000000-0000-4000-8000-000000000001',
    target_name: 'Mars',
    room_uuid: '60000000-0000-4000-8000-000000000002',
    room_name: 'Room 2',
    time_slot_uuid: '70000000-0000-4000-8000-000000000002',
    day_of_week: 2,
    starts_at_minute: 480,
    ends_at_minute: 540,
    is_locked: false,
  },
];

describe('schedule views', () => {
  it('accepts supported view kinds and defaults invalid values to teacher', () => {
    expect(parseScheduleViewKind('section')).toBe('section');
    expect(parseScheduleViewKind('room')).toBe('room');
    expect(parseScheduleViewKind('internal_teacher_id')).toBe('teacher');
  });

  it('filters schedule entries only by their public resource UUID', () => {
    expect(
      filterScheduleEntries(entries, 'teacher', '30000000-0000-4000-8000-000000000001'),
    ).toEqual([entries[0]]);
    expect(
      filterScheduleEntries(entries, 'section', '50000000-0000-4000-8000-000000000001'),
    ).toEqual(entries);
    expect(filterScheduleEntries(entries, 'room', '60000000-0000-4000-8000-000000000002')).toEqual([
      entries[1],
    ]);
    expect(filterScheduleEntries(entries, 'teacher', '')).toEqual([]);
  });

  it('derives truthful totals from the filtered meetings', () => {
    expect(summarizeScheduleEntries(entries)).toEqual({
      meetingCount: 2,
      instructionalMinutes: 120,
      subjectCount: 2,
    });
  });
});
