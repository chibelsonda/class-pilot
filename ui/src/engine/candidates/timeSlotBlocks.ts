import type { TimeSlot } from '../domain/types';
import type { UUID } from '@/shared/schemas/identifiers';

export interface TimeSlotBlock {
  time_slot_uuid: UUID;
  time_slot_uuids: UUID[];
  day: TimeSlot['day'];
  start_minute: number;
  end_minute: number;
}

export function buildTimeSlotBlocks(
  timeSlots: TimeSlot[],
  allowedTimeSlotUuids: UUID[],
  consecutivePeriods: number,
  durationMinutes: number,
): TimeSlotBlock[] {
  const allowed = new Set(allowedTimeSlotUuids);
  const instructional = timeSlots
    .filter((slot) => slot.is_instructional && allowed.has(slot.uuid))
    .sort(
      (left, right) =>
        left.day - right.day ||
        left.shift_uuid.localeCompare(right.shift_uuid) ||
        left.start_minute - right.start_minute,
    );
  const blocks: TimeSlotBlock[] = [];

  for (const first of instructional) {
    const block = [first];
    while (block.length < consecutivePeriods) {
      const previous = block[block.length - 1];
      if (!previous) break;
      const next = instructional.find(
        (slot) =>
          slot.day === first.day &&
          slot.shift_uuid === first.shift_uuid &&
          slot.start_minute === previous.end_minute,
      );
      if (!next || block.some((slot) => slot.uuid === next.uuid)) break;
      block.push(next);
    }
    const last = block[block.length - 1];
    if (
      block.length !== consecutivePeriods ||
      !last ||
      last.end_minute - first.start_minute !== durationMinutes
    ) {
      continue;
    }
    blocks.push({
      time_slot_uuid: first.uuid,
      time_slot_uuids: block.map((slot) => slot.uuid),
      day: first.day,
      start_minute: first.start_minute,
      end_minute: last.end_minute,
    });
  }
  return blocks;
}
