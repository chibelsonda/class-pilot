import type { SchedulingProblem } from '@/engine/domain/types';
import type { ScheduleEntryApiRow } from '@/shared/types/database';
import type { GenerationSettings } from '../schemas/generation';

function shouldPreserve(entry: ScheduleEntryApiRow, settings: GenerationSettings): boolean {
  if (entry.is_locked) return true;
  if (settings.regeneration_scope === 'teacher') {
    return entry.teacher_uuid !== settings.scope_resource_uuid;
  }
  if (settings.regeneration_scope === 'section') {
    return entry.target_uuid !== settings.scope_resource_uuid;
  }
  return false;
}

export function applyRegenerationBaseline(
  problem: SchedulingProblem,
  baselineEntries: ScheduleEntryApiRow[],
  settings: GenerationSettings,
): SchedulingProblem {
  if (!settings.base_schedule_version_uuid) return problem;

  const lockedEntries = new Map(
    problem.locked_entries.map((entry) => [
      `${entry.assignment_uuid}:${entry.meeting_index}`,
      entry,
    ]),
  );
  for (const entry of baselineEntries) {
    if (!shouldPreserve(entry, settings)) continue;
    lockedEntries.set(`${entry.assignment_uuid}:${entry.meeting_index}`, {
      uuid: entry.entry_uuid,
      assignment_uuid: entry.assignment_uuid,
      meeting_index: entry.meeting_index,
      time_slot_uuid: entry.time_slot_uuid,
      room_uuid: entry.room_uuid,
      is_locked: true,
      persisted_is_locked: entry.is_locked,
    });
  }

  return { ...problem, locked_entries: [...lockedEntries.values()] };
}
