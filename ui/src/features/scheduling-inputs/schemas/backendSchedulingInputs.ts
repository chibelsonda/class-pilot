import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

const slotTypeSchema = z.enum(['instructional', 'break', 'reserved']);

export const backendScheduleShiftSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  academic_term_uuid: uuidSchema,
  name: z.string(),
  code: z.string(),
  starts_at_minute: z.number().int(),
  ends_at_minute: z.number().int(),
  is_active: z.boolean(),
  section_uuids: z.array(uuidSchema),
  section_names: z.array(z.string()),
  time_slot_count: z.number().int().nonnegative(),
});

export const backendScheduleTimeSlotSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  shift_uuid: uuidSchema,
  day_of_week: z.number().int(),
  sequence: z.number().int(),
  label: z.string(),
  starts_at_minute: z.number().int(),
  ends_at_minute: z.number().int(),
  slot_type: slotTypeSchema,
  is_active: z.boolean(),
});

export type BackendScheduleShift = z.infer<typeof backendScheduleShiftSchema>;
export type BackendScheduleTimeSlot = z.infer<typeof backendScheduleTimeSlotSchema>;
