import { z } from 'zod';
import { requiredUuidSchema } from '@/shared/schemas/identifiers';

export const scheduleEntryEditSchema = z.object({
  time_slot_uuid: requiredUuidSchema('Select a time slot'),
  room_uuid: requiredUuidSchema('Select a room'),
});
export type ScheduleEntryEditValues = z.infer<typeof scheduleEntryEditSchema>;

export const scheduleEntrySwapSchema = z.object({
  second_entry_uuid: requiredUuidSchema('Select another timetable entry'),
});
export type ScheduleEntrySwapValues = z.infer<typeof scheduleEntrySwapSchema>;

export const reviewDecisionSchema = z
  .object({
    action: z.enum(['approve', 'request_changes']),
    comment: z.string().trim().max(2000).default(''),
  })
  .superRefine((value, context) => {
    if (value.action === 'request_changes' && !value.comment) {
      context.addIssue({
        code: 'custom',
        path: ['comment'],
        message: 'Explain the changes that are required',
      });
    }
  });
export type ReviewDecisionValues = z.infer<typeof reviewDecisionSchema>;
