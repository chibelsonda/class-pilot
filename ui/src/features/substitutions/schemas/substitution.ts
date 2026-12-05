import { z } from 'zod';
import { emptyOrUuidSchema, requiredUuidSchema } from '@/shared/schemas/identifiers';

const absenceSelectionSchema = emptyOrUuidSchema('Select a valid approved absence');
const substituteSelectionSchema = emptyOrUuidSchema('Select a valid substitute teacher');
const roomSelectionSchema = emptyOrUuidSchema('Select a valid replacement room');

export const absenceReviewSchema = z
  .object({
    decision: z.enum(['approved', 'rejected']),
    review_note: z.string().trim().max(500),
  })
  .superRefine((value, context) => {
    if (value.decision === 'rejected' && value.review_note.length < 2) {
      context.addIssue({
        code: z.ZodIssueCode.custom,
        path: ['review_note'],
        message: 'Add a short reason when rejecting an absence.',
      });
    }
  });

export const scheduleExceptionSchema = z
  .object({
    occurrence_date: z.string().date(),
    exception_type: z.enum(['substitution', 'room_change', 'cancellation']),
    entry_uuid: requiredUuidSchema('Select a timetable meeting'),
    absence_uuid: absenceSelectionSchema,
    substitute_teacher_uuid: substituteSelectionSchema,
    replacement_room_uuid: roomSelectionSchema,
    reason: z.string().trim().min(3, 'Enter at least 3 characters.').max(500),
  })
  .superRefine((value, context) => {
    if (value.exception_type === 'substitution') {
      if (!value.absence_uuid) {
        context.addIssue({
          code: z.ZodIssueCode.custom,
          path: ['absence_uuid'],
          message: 'Select the approved absence for this meeting.',
        });
      }
      if (!value.substitute_teacher_uuid) {
        context.addIssue({
          code: z.ZodIssueCode.custom,
          path: ['substitute_teacher_uuid'],
          message: 'Select a qualified substitute teacher.',
        });
      }
    }
    if (value.exception_type === 'room_change' && !value.replacement_room_uuid) {
      context.addIssue({
        code: z.ZodIssueCode.custom,
        path: ['replacement_room_uuid'],
        message: 'Select the replacement room.',
      });
    }
  });

export const exceptionReviewSchema = absenceReviewSchema;

export type AbsenceReviewValues = z.infer<typeof absenceReviewSchema>;
export type ScheduleExceptionValues = z.infer<typeof scheduleExceptionSchema>;
export type ExceptionReviewValues = z.infer<typeof exceptionReviewSchema>;
