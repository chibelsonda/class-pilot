export interface TimetableGridEntry {
  day_of_week: number;
  starts_at_minute: number;
  ends_at_minute: number;
}

export interface TimetableGridSlot {
  key: string;
  startsAtMinute: number;
  endsAtMinute: number;
}

export interface TimetableCellSortableEntry {
  subject_name: string;
  target_name: string;
  teacher_name?: string;
  entry_uuid?: string;
}

/**
 * Keeps simultaneous meetings in a predictable order in every timetable view.
 * Subjects are the primary key so a day/time cell is easy to scan; the target,
 * teacher, and public entry UUID provide deterministic tie-breakers.
 */
export function compareTimetableCellEntries<TEntry extends TimetableCellSortableEntry>(
  left: TEntry,
  right: TEntry,
): number {
  return (
    left.subject_name.localeCompare(right.subject_name, undefined, {
      numeric: true,
      sensitivity: 'base',
    }) ||
    left.target_name.localeCompare(right.target_name, undefined, {
      numeric: true,
      sensitivity: 'base',
    }) ||
    (left.teacher_name ?? '').localeCompare(right.teacher_name ?? '', undefined, {
      numeric: true,
      sensitivity: 'base',
    }) ||
    (left.entry_uuid ?? '').localeCompare(right.entry_uuid ?? '')
  );
}

export function timetableSlotKey(startsAtMinute: number, endsAtMinute: number): string {
  return `${startsAtMinute}-${endsAtMinute}`;
}

export function buildTimetableSlots(
  entries: readonly TimetableGridEntry[],
  configuredSlots: readonly TimetableGridEntry[] = [],
): TimetableGridSlot[] {
  const slots = new Map<string, TimetableGridSlot>();

  for (const entry of [...configuredSlots, ...entries]) {
    const key = timetableSlotKey(entry.starts_at_minute, entry.ends_at_minute);
    slots.set(key, {
      key,
      startsAtMinute: entry.starts_at_minute,
      endsAtMinute: entry.ends_at_minute,
    });
  }

  return [...slots.values()].sort(
    (left, right) =>
      left.startsAtMinute - right.startsAtMinute || left.endsAtMinute - right.endsAtMinute,
  );
}

export function entriesInTimetableCell<TEntry extends TimetableGridEntry>(
  entries: readonly TEntry[],
  day: number,
  slot: TimetableGridSlot,
): TEntry[] {
  return entries.filter(
    (entry) =>
      entry.day_of_week === day &&
      entry.starts_at_minute === slot.startsAtMinute &&
      entry.ends_at_minute === slot.endsAtMinute,
  );
}
