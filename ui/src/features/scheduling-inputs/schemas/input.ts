import { z } from 'zod';
import { nullableUuidSchema, requiredUuidSchema } from '@/shared/schemas/identifiers';
import {
  isSupportedMeetingDuration,
  SUPPORTED_MEETING_DURATION_MESSAGE,
} from '@/shared/lib/schedulingDurations';

export const schedulingInputKindSchema = z.enum([
  'shifts',
  'availability',
  'assignments',
  'readiness',
]);
export type SchedulingInputKind = z.infer<typeof schedulingInputKindSchema>;

const timeSchema = z
  .string()
  .regex(/^([01]\d|2[0-3]):(?:00|15|30|45)$/, 'Use 15-minute increments (:00, :15, :30, or :45)');
const teacherSelectionSchema = requiredUuidSchema('Select a teacher');

function refineTimeRange<T extends { starts_at: string; ends_at: string }>(
  value: T,
  context: z.RefinementCtx,
): void {
  if (value.starts_at >= value.ends_at) {
    context.addIssue({
      code: 'custom',
      path: ['ends_at'],
      message: 'End time must be after the start time',
    });
  }
}

export const shiftFormSchema = z
  .object({
    name: z.string().trim().min(2).max(100),
    code: z.string().trim().max(30).default(''),
    starts_at: timeSchema,
    ends_at: timeSchema,
    section_uuids: z
      .array(requiredUuidSchema('Select a valid section'))
      .min(1, 'Select at least one section'),
  })
  .superRefine(refineTimeRange);
export type ShiftFormValues = z.infer<typeof shiftFormSchema>;

export const timeSlotFormSchema = z
  .object({
    day_of_week: z.coerce.number().int().min(1).max(6),
    sequence: z.coerce.number().int().min(1).max(40),
    label: z.string().trim().min(1).max(80),
    starts_at: timeSchema,
    ends_at: timeSchema,
    slot_type: z.enum(['instructional', 'break', 'reserved']),
  })
  .superRefine(refineTimeRange);
export type TimeSlotFormValues = z.infer<typeof timeSlotFormSchema>;

export const availabilityFormSchema = z
  .object({
    teacher_uuid: teacherSelectionSchema,
    day_of_week: z.coerce.number().int().min(1).max(6),
    starts_at: timeSchema,
    ends_at: timeSchema,
    availability_type: z.enum(['available', 'unavailable', 'preferred']),
    note: z.string().trim().max(250).default(''),
  })
  .superRefine(refineTimeRange);
export type AvailabilityFormValues = z.infer<typeof availabilityFormSchema>;

export const assignmentFormSchema = z.object({
  teacher_uuid: teacherSelectionSchema,
  subject_uuid: requiredUuidSchema('Select a subject'),
  target_type: z.enum(['section', 'learning_group']),
  target_uuid: requiredUuidSchema('Select a section or learning group'),
  meetings_per_week: z.coerce.number().int().min(1).max(12),
  meeting_duration_minutes: z.coerce
    .number()
    .int()
    .refine(isSupportedMeetingDuration, SUPPORTED_MEETING_DURATION_MESSAGE),
  required_instructional_minutes: z.coerce.number().int().min(1).max(10000),
  consecutive_periods: z.coerce.number().int().min(1).max(6),
  required_room_type: z.string().trim().max(100).default(''),
  preferred_room_uuid: nullableUuidSchema.default(null),
  is_locked: z.boolean().default(false),
});
export type AssignmentFormValues = z.infer<typeof assignmentFormSchema>;

export const teacherLoadSchema = z
  .object({
    teacher_uuid: teacherSelectionSchema,
    max_daily_minutes: z.coerce.number().int().min(30).max(1440),
    max_weekly_minutes: z.coerce.number().int().min(30).max(10000),
    policy_applies: z.boolean().default(true),
    overload_authorization_reference: z.string().trim().max(250).default(''),
  })
  .superRefine((value, context) => {
    if (value.max_weekly_minutes < value.max_daily_minutes) {
      context.addIssue({
        code: 'custom',
        path: ['max_weekly_minutes'],
        message: 'Weekly limit cannot be below the daily limit',
      });
    }
    if (!value.policy_applies) return;
    if (value.max_daily_minutes > 480) {
      context.addIssue({
        code: 'custom',
        path: ['max_daily_minutes'],
        message: 'DepEd public-school teaching load cannot exceed 480 minutes per day',
      });
    }
    if (value.max_weekly_minutes > 2400) {
      context.addIssue({
        code: 'custom',
        path: ['max_weekly_minutes'],
        message: 'DepEd public-school teaching load cannot exceed 2,400 minutes per week',
      });
    }
    const overloadRequested = value.max_daily_minutes > 360 || value.max_weekly_minutes > 1800;
    if (overloadRequested && value.overload_authorization_reference.length < 3) {
      context.addIssue({
        code: 'custom',
        path: ['overload_authorization_reference'],
        message: 'Enter the approved overload authorization reference',
      });
    }
  });
export type TeacherLoadValues = z.infer<typeof teacherLoadSchema>;

export function timeToMinute(value: string): number {
  const [hours = 0, minutes = 0] = value.split(':').map(Number);
  return hours * 60 + minutes;
}

export function minuteToTime(value: number): string {
  return `${String(Math.floor(value / 60)).padStart(2, '0')}:${String(value % 60).padStart(2, '0')}`;
}
