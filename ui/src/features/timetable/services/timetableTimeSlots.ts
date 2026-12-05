import {
  listShifts,
  listTimeSlots,
} from '@/features/scheduling-inputs/services/schedulingInputsService';
import type { ScheduleTimeSlotApiRow } from '@/shared/types/database';

export async function listConfiguredTermTimeSlots(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<ScheduleTimeSlotApiRow[]> {
  const shifts = await listShifts(schoolUuid, academicTermUuid);
  const activeShifts = shifts.filter((shift) => shift.is_active);
  const slotsByShift = await Promise.all(
    activeShifts.map((shift) => listTimeSlots(schoolUuid, shift.uuid)),
  );

  return slotsByShift.flat().filter((slot) => slot.is_active);
}
