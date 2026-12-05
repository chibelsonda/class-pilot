import {
  compareTimetableCellEntries,
  type TimetableCellSortableEntry,
  type TimetableGridEntry,
} from './timetableGrid';

export const TIMELINE_VISUAL_INTERVAL_MINUTES = 15;
// Keep labels on the same 15-minute cadence as the visual grid so quarter-hour
// starts (for example 7:15 and 7:45) are explicit and easy to scan.
export const TIMELINE_LABEL_INTERVAL_MINUTES = 15;
export const TIMELINE_SNAP_INTERVAL_MINUTES = 15;
export const TIMELINE_PIXELS_PER_MINUTE = 2.2;
export const TIMELINE_DEFAULT_START_MINUTE = 7 * 60;

export interface TimetableTimelineBounds {
  startsAtMinute: number;
  endsAtMinute: number;
}

export interface TimetableTimelineLabel {
  minute: number;
  offsetPercent: number;
}

export interface TimetableTimelineSlotPosition {
  minute: number;
  top: number;
  height: number;
}

export interface TimetableTimelineLayout<TEntry extends TimetableGridEntry> {
  entry: TEntry;
  lane: number;
  laneCount: number;
  topMinutes: number;
  durationMinutes: number;
}

export interface TimetableTimelineEntry {
  topMinutes: number;
  durationMinutes: number;
}

function floorToInterval(minute: number, interval: number): number {
  return Math.floor(minute / interval) * interval;
}

function ceilToInterval(minute: number, interval: number): number {
  return Math.ceil(minute / interval) * interval;
}

function rangesOverlap(left: TimetableGridEntry, right: TimetableGridEntry): boolean {
  return (
    left.starts_at_minute < right.ends_at_minute && right.starts_at_minute < left.ends_at_minute
  );
}

export function snapTimelineMinute(
  minute: number,
  interval = TIMELINE_SNAP_INTERVAL_MINUTES,
): number {
  if (!Number.isFinite(minute) || interval <= 0) return minute;
  return Math.round(minute / interval) * interval;
}

export function buildTimetableTimelineBounds(
  entries: readonly TimetableGridEntry[],
  configuredSlots: readonly TimetableGridEntry[] = [],
  interval = TIMELINE_VISUAL_INTERVAL_MINUTES,
): TimetableTimelineBounds {
  const source = [...configuredSlots, ...entries];
  if (!source.length) {
    return { startsAtMinute: 7 * 60, endsAtMinute: 17 * 60 };
  }

  const startsAtMinute = floorToInterval(
    Math.min(TIMELINE_DEFAULT_START_MINUTE, ...source.map((item) => item.starts_at_minute)),
    interval,
  );
  const endsAtMinute = Math.max(
    startsAtMinute + interval,
    ceilToInterval(Math.max(...source.map((item) => item.ends_at_minute)), interval),
  );

  return { startsAtMinute, endsAtMinute };
}

export function buildTimetableTimelineLabels(
  bounds: TimetableTimelineBounds,
  interval = TIMELINE_LABEL_INTERVAL_MINUTES,
): TimetableTimelineLabel[] {
  const labels: TimetableTimelineLabel[] = [];
  const duration = bounds.endsAtMinute - bounds.startsAtMinute;

  for (let minute = bounds.startsAtMinute; minute <= bounds.endsAtMinute; minute += interval) {
    labels.push({
      minute,
      offsetPercent: ((minute - bounds.startsAtMinute) / duration) * 100,
    });
  }

  if (labels.at(-1)?.minute !== bounds.endsAtMinute) {
    labels.push({
      minute: bounds.endsAtMinute,
      offsetPercent: 100,
    });
  }

  return labels;
}

export function buildTimetableTimelineSlots(
  bounds: TimetableTimelineBounds,
  entries: readonly TimetableTimelineEntry[],
  minimumCardHeight: number,
): TimetableTimelineSlotPosition[] {
  const baseSlotHeight = TIMELINE_VISUAL_INTERVAL_MINUTES * TIMELINE_PIXELS_PER_MINUTE;
  const slots: TimetableTimelineSlotPosition[] = [];
  let top = 0;

  for (
    let minute = bounds.startsAtMinute;
    minute < bounds.endsAtMinute;
    minute += TIMELINE_VISUAL_INTERVAL_MINUTES
  ) {
    const slotEnd = Math.min(bounds.endsAtMinute, minute + TIMELINE_VISUAL_INTERVAL_MINUTES);
    let requiredHeight = baseSlotHeight;

    for (const entry of entries) {
      const entryEnd = entry.topMinutes + entry.durationMinutes;
      const overlapMinutes = Math.max(
        0,
        Math.min(entryEnd, slotEnd) - Math.max(entry.topMinutes, minute),
      );
      if (!overlapMinutes || entry.durationMinutes <= 0) continue;

      const cardHeight = Math.max(
        minimumCardHeight,
        entry.durationMinutes * TIMELINE_PIXELS_PER_MINUTE - 8,
      );
      requiredHeight = Math.max(
        requiredHeight,
        (cardHeight * overlapMinutes) / entry.durationMinutes,
      );
    }

    const height = Math.max(baseSlotHeight, requiredHeight);
    slots.push({ minute, top, height });
    top += height;
  }

  return slots;
}

export function buildTimetableTimelineLayouts<
  TEntry extends TimetableGridEntry & TimetableCellSortableEntry,
>(entries: readonly TEntry[], day: number): TimetableTimelineLayout<TEntry>[] {
  const dayEntries = entries
    .filter((entry) => entry.day_of_week === day)
    .sort(
      (left, right) =>
        left.starts_at_minute - right.starts_at_minute ||
        left.ends_at_minute - right.ends_at_minute ||
        compareTimetableCellEntries(left, right),
    );
  const lanes: TEntry[][] = [];
  const layouts: TimetableTimelineLayout<TEntry>[] = [];

  for (const entry of dayEntries) {
    let lane = lanes.findIndex((laneEntries) =>
      laneEntries.every((existingEntry) => !rangesOverlap(existingEntry, entry)),
    );
    if (lane === -1) {
      lane = lanes.length;
      lanes.push([]);
    }
    lanes[lane]?.push(entry);
    layouts.push({
      entry,
      lane,
      laneCount: 0,
      line: 0,
      column: 0,
      lineCount: 0,
      topMinutes: entry.starts_at_minute,
      durationMinutes: Math.max(1, entry.ends_at_minute - entry.starts_at_minute),
    });
  }

  const laneCount = lanes.length;
  return layouts.map((layout) => ({
    ...layout,
    laneCount,
  }));
}
