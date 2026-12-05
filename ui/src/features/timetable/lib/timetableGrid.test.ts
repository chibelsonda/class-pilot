import { describe, expect, it } from 'vitest';
import {
  buildTimetableSlots,
  compareTimetableCellEntries,
  entriesInTimetableCell,
} from './timetableGrid';

const entries = [
  { uuid: 'monday-first', day_of_week: 1, starts_at_minute: 510, ends_at_minute: 570 },
  { uuid: 'tuesday-first', day_of_week: 2, starts_at_minute: 450, ends_at_minute: 510 },
  { uuid: 'monday-second', day_of_week: 1, starts_at_minute: 450, ends_at_minute: 510 },
  { uuid: 'duplicate-slot', day_of_week: 1, starts_at_minute: 450, ends_at_minute: 510 },
] as const;

describe('timetable grid', () => {
  it('builds unique chronological rows from scheduled intervals', () => {
    expect(buildTimetableSlots(entries)).toEqual([
      { key: '450-510', startsAtMinute: 450, endsAtMinute: 510 },
      { key: '510-570', startsAtMinute: 510, endsAtMinute: 570 },
    ]);
  });

  it('includes configured empty periods and keeps scheduled fallback intervals', () => {
    const configuredSlots = [
      { day_of_week: 1, starts_at_minute: 420, ends_at_minute: 450 },
      { day_of_week: 2, starts_at_minute: 420, ends_at_minute: 450 },
      { day_of_week: 1, starts_at_minute: 450, ends_at_minute: 510 },
      { day_of_week: 1, starts_at_minute: 570, ends_at_minute: 630 },
    ];

    expect(buildTimetableSlots(entries, configuredSlots)).toEqual([
      { key: '420-450', startsAtMinute: 420, endsAtMinute: 450 },
      { key: '450-510', startsAtMinute: 450, endsAtMinute: 510 },
      { key: '510-570', startsAtMinute: 510, endsAtMinute: 570 },
      { key: '570-630', startsAtMinute: 570, endsAtMinute: 630 },
    ]);
  });

  it('keeps simultaneous meetings together in their day and time cell', () => {
    const firstSlot = buildTimetableSlots(entries)[0];
    expect(firstSlot).toBeDefined();
    if (!firstSlot) return;

    expect(entriesInTimetableCell(entries, 1, firstSlot).map((entry) => entry.uuid)).toEqual([
      'monday-second',
      'duplicate-slot',
    ]);
    expect(entriesInTimetableCell(entries, 2, firstSlot).map((entry) => entry.uuid)).toEqual([
      'tuesday-first',
    ]);
  });

  it('sorts simultaneous meetings by subject with natural numeric ordering', () => {
    const simultaneous = [
      { subject_name: 'Mathematics 10', target_name: 'Grade 10', entry_uuid: 'math-10' },
      { subject_name: 'English 7', target_name: 'Grade 7', entry_uuid: 'english-7' },
      { subject_name: 'Mathematics 7', target_name: 'Grade 7', entry_uuid: 'math-7' },
    ];

    expect(
      simultaneous.sort(compareTimetableCellEntries).map((entry) => entry.subject_name),
    ).toEqual(['English 7', 'Mathematics 7', 'Mathematics 10']);
  });
});
