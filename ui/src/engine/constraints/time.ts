import type { AvailabilityWindow, DayOfWeek, TimeRange } from '../domain/types';

export function overlaps(left: TimeRange, right: TimeRange): boolean {
  return left.start_minute < right.end_minute && right.start_minute < left.end_minute;
}

export function contains(outer: TimeRange, inner: TimeRange): boolean {
  return outer.start_minute <= inner.start_minute && inner.end_minute <= outer.end_minute;
}

export function isRangeCoveredByWindows(
  day: DayOfWeek,
  range: TimeRange,
  windows: AvailabilityWindow[],
): boolean {
  const ordered = windows
    .filter(
      (window) =>
        window.day === day &&
        window.end_minute > range.start_minute &&
        window.start_minute < range.end_minute,
    )
    .sort((left, right) => left.start_minute - right.start_minute);

  let coveredUntil = range.start_minute;
  for (const window of ordered) {
    if (window.start_minute > coveredUntil) return false;
    coveredUntil = Math.max(coveredUntil, window.end_minute);
    if (coveredUntil >= range.end_minute) return true;
  }
  return false;
}
