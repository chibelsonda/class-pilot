import { csvCell } from '@/shared/lib/spreadsheet';
import { formatMinuteOfDay } from '@/shared/utils/time';
import type { TeacherPortalScheduleEntryApiRow } from '@/shared/types/database';

const dayNames: Record<number, string> = {
  1: 'Monday',
  2: 'Tuesday',
  3: 'Wednesday',
  4: 'Thursday',
  5: 'Friday',
  6: 'Saturday',
};

export function buildTeacherProgramCsv(entries: TeacherPortalScheduleEntryApiRow[]): string {
  const rows = entries.map((entry) => [
    dayNames[entry.day_of_week] ?? `Day ${entry.day_of_week}`,
    formatMinuteOfDay(entry.starts_at_minute),
    formatMinuteOfDay(entry.ends_at_minute),
    entry.subject_code,
    entry.subject_name,
    entry.target_name,
    entry.room_name,
  ]);
  return [['Day', 'Start', 'End', 'Subject code', 'Subject', 'Class', 'Room'], ...rows]
    .map((row) => row.map(csvCell).join(','))
    .join('\r\n');
}

export function downloadTeacherProgramCsv(
  teacherName: string,
  entries: TeacherPortalScheduleEntryApiRow[],
): void {
  const blob = new Blob([buildTeacherProgramCsv(entries)], { type: 'text/csv;charset=utf-8' });
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = `${teacherName.toLowerCase().replace(/[^a-z0-9]+/g, '-')}-teaching-program.csv`;
  anchor.click();
  URL.revokeObjectURL(url);
}
