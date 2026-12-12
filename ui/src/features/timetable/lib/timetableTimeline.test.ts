import { describe, expect, it } from 'vitest';
import {
  buildTimetableTimelineBounds,
  buildTimetableTimelineLabels,
  buildTimetableTimelineLayouts,
  buildTimetableTimelineSlots,
  snapTimelineMinute,
} from './timetableTimeline';

const entries = [
  {
    entry_uuid: 'math',
    day_of_week: 1,
    starts_at_minute: 450,
    ends_at_minute: 495,
    subject_name: 'Mathematics 7',
    target_name: 'Grade 7 - A',
    teacher_name: 'Ms. Santos',
  },
  {
    entry_uuid: 'english',
    day_of_week: 1,
    starts_at_minute: 480,
    ends_at_minute: 540,
    subject_name: 'English 7',
    target_name: 'Grade 7 - B',
    teacher_name: 'Mr. Cruz',
  },
  {
    entry_uuid: 'science',
    day_of_week: 1,
    starts_at_minute: 495,
    ends_at_minute: 540,
    subject_name: 'Science 7',
    target_name: 'Grade 7 - C',
    teacher_name: 'Ms. Reyes',
  },
] as const;

describe('timetable timeline geometry', () => {
  it('keeps exact minute ranges while rounding only the visual bounds', () => {
    expect(buildTimetableTimelineBounds(entries)).toEqual({
      startsAtMinute: 420,
      endsAtMinute: 540,
    });
  });

  it('preserves schedules earlier than the default 7:00 AM boundary', () => {
    expect(
      buildTimetableTimelineBounds([
        {
          ...entries[0],
          starts_at_minute: 390,
          ends_at_minute: 435,
        },
      ]),
    ).toEqual({ startsAtMinute: 390, endsAtMinute: 435 });
  });

  it('creates readable labels and includes a non-aligned end boundary', () => {
    const bounds = { startsAtMinute: 450, endsAtMinute: 526 };
    expect(buildTimetableTimelineLabels(bounds).map((label) => label.minute)).toEqual([
      450, 465, 480, 495, 510, 525, 526,
    ]);
  });

  it('uses half-open intervals when assigning overlap lanes', () => {
    const layouts = buildTimetableTimelineLayouts(entries, 1);
    expect(layouts.map((layout) => [layout.entry.entry_uuid, layout.lane])).toEqual([
      ['math', 0],
      ['english', 1],
      ['science', 0],
    ]);
    expect(
      buildTimetableTimelineLayouts([entries[0], entries[2]], 1).map((layout) => layout.lane),
    ).toEqual([0, 0]);
  });

  it('allocates a horizontal lane for every simultaneous entry', () => {
    const layouts = buildTimetableTimelineLayouts(
      [
        ...entries,
        {
          entry_uuid: 'art',
          day_of_week: 1,
          starts_at_minute: 450,
          ends_at_minute: 540,
          subject_name: 'Arts 7',
          target_name: 'Grade 7 - D',
          teacher_name: 'Ms. Flores',
        },
        {
          entry_uuid: 'music',
          day_of_week: 1,
          starts_at_minute: 450,
          ends_at_minute: 540,
          subject_name: 'Music 7',
          target_name: 'Grade 7 - E',
          teacher_name: 'Mr. Aquino',
        },
      ],
      1,
    );

    expect(layouts.map((layout) => [layout.entry.entry_uuid, layout.lane])).toEqual([
      ['math', 0],
      ['art', 1],
      ['music', 2],
      ['english', 3],
      ['science', 0],
    ]);
    expect(layouts.every((layout) => layout.laneCount === 4)).toBe(true);
  });

  it('snaps editor positions to quarter-hour increments', () => {
    expect(snapTimelineMinute(452)).toBe(450);
    expect(snapTimelineMinute(458)).toBe(465);
  });

  it('distributes stacked card height across the interval it occupies', () => {
    const slots = buildTimetableTimelineSlots(
      { startsAtMinute: 450, endsAtMinute: 495 },
      Array.from({ length: 5 }, () => entries[0]),
      64,
    );

    expect(slots).toHaveLength(3);
    expect(slots.reduce((height, slot) => height + slot.height, 0)).toBeCloseTo(99);
  });

  it('reserves enough pixels per minute when meetings occupy only part of a slot', () => {
    const slots = buildTimetableTimelineSlots(
      { startsAtMinute: 840, endsAtMinute: 910 },
      [{ ...entries[0], starts_at_minute: 845, ends_at_minute: 890 }],
      144,
    );

    expect(slots.slice(0, 4).map(({ height }) => height)).toEqual([48, 48, 48, 48]);
    expect(slots.at(-1)?.height).toBeCloseTo(22);
  });
});
