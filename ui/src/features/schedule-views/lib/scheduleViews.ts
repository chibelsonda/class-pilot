import type { ScheduleEntryApiRow } from '@/shared/types/database';

export const scheduleViewKinds = ['teacher', 'section', 'room'] as const;

export type ScheduleViewKind = (typeof scheduleViewKinds)[number];

export interface ScheduleViewSummary {
  meetingCount: number;
  instructionalMinutes: number;
  subjectCount: number;
}

export function parseScheduleViewKind(value: unknown): ScheduleViewKind {
  if (value === 'section' || value === 'room') return value;
  return 'teacher';
}

export function filterScheduleEntries(
  entries: readonly ScheduleEntryApiRow[],
  kind: ScheduleViewKind,
  resourceUuid: string,
): ScheduleEntryApiRow[] {
  if (!resourceUuid) return [];

  return entries.filter((entry) => {
    if (kind === 'teacher') return entry.teacher_uuid === resourceUuid;
    if (kind === 'section') return entry.target_uuid === resourceUuid;
    return entry.room_uuid === resourceUuid;
  });
}

export function summarizeScheduleEntries(
  entries: readonly ScheduleEntryApiRow[],
): ScheduleViewSummary {
  return {
    meetingCount: entries.length,
    instructionalMinutes: entries.reduce(
      (total, entry) => total + (entry.ends_at_minute - entry.starts_at_minute),
      0,
    ),
    subjectCount: new Set(entries.map((entry) => entry.subject_uuid)).size,
  };
}
