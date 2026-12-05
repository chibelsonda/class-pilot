import type {
  ScheduleConflictKind,
  ScheduleConflictMetadata,
} from '@/shared/lib/scheduleOperationError';

export type BlockingConflictReason = ScheduleConflictKind | 'target';
export type BlockingConflictReasons = Record<string, BlockingConflictReason[]>;

export interface ConflictGridEntry {
  entry_uuid: string;
  teacher_uuid: string;
  target_uuid: string;
  room_uuid: string;
  day_of_week: number;
  starts_at_minute: number;
  ends_at_minute: number;
}

export interface SelectedScheduleSlot {
  day_of_week: number;
  starts_at_minute: number;
}

interface FindBlockingEntriesInput {
  entries: ConflictGridEntry[];
  movingEntry: ConflictGridEntry;
  selectedSlot: SelectedScheduleSlot;
  selectedRoomUuid: string;
  conflict: ScheduleConflictMetadata | null;
}

const conflictReasonLabels: Record<BlockingConflictReason, string> = {
  teacher: 'Teacher conflict',
  room: 'Room conflict',
  section: 'Section conflict',
  learning_group: 'Learning-group conflict',
  target: 'Section or learning-group conflict',
};

function overlaps(
  leftStart: number,
  leftEnd: number,
  rightStart: number,
  rightEnd: number,
): boolean {
  return leftStart < rightEnd && rightStart < leftEnd;
}

export function findBlockingEntryUuids({
  entries,
  movingEntry,
  selectedSlot,
  selectedRoomUuid,
  conflict,
}: FindBlockingEntriesInput): string[] {
  return Object.keys(
    findBlockingEntryReasons({
      entries,
      movingEntry,
      selectedSlot,
      selectedRoomUuid,
      conflict,
    }),
  );
}

export function findBlockingEntryReasons({
  entries,
  movingEntry,
  selectedSlot,
  selectedRoomUuid,
  conflict,
}: FindBlockingEntriesInput): BlockingConflictReasons {
  const reasonsByEntry: BlockingConflictReasons = {};

  if (
    conflict?.conflictingEntryUuid &&
    entries.some((entry) => entry.entry_uuid === conflict.conflictingEntryUuid)
  ) {
    reasonsByEntry[conflict.conflictingEntryUuid] = [conflict.kind];
    return reasonsByEntry;
  }

  const duration = movingEntry.ends_at_minute - movingEntry.starts_at_minute;
  const selectedEnd = selectedSlot.starts_at_minute + duration;

  entries
    .filter((entry) => entry.entry_uuid !== movingEntry.entry_uuid)
    .filter(
      (entry) =>
        entry.day_of_week === selectedSlot.day_of_week &&
        overlaps(
          entry.starts_at_minute,
          entry.ends_at_minute,
          selectedSlot.starts_at_minute,
          selectedEnd,
        ),
    )
    .forEach((entry) => {
      const sameTeacher = entry.teacher_uuid === movingEntry.teacher_uuid;
      const sameRoom = entry.room_uuid === selectedRoomUuid;
      const sameTarget = entry.target_uuid === movingEntry.target_uuid;
      const reasons: BlockingConflictReason[] = [];

      if (!conflict || conflict.kind === 'teacher') {
        if (sameTeacher) reasons.push('teacher');
      }
      if (!conflict || conflict.kind === 'room') {
        if (sameRoom) reasons.push('room');
      }
      if (!conflict || conflict.kind === 'section' || conflict.kind === 'learning_group') {
        if (sameTarget) reasons.push(conflict?.kind ?? 'target');
      }

      if (reasons.length > 0) reasonsByEntry[entry.entry_uuid] = reasons;
    });

  return reasonsByEntry;
}

export function blockingConflictReasonLabel(
  reasons: readonly BlockingConflictReason[],
): string {
  const labels = [...new Set(reasons.map((reason) => conflictReasonLabels[reason]))];
  return labels.join(' + ') || 'Blocking conflict';
}
