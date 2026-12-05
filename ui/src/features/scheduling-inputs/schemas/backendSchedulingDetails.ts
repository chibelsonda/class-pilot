import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendTeacherAvailabilitySchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  academic_term_uuid: uuidSchema,
  teacher_uuid: uuidSchema,
  teacher_name: z.string(),
  day_of_week: z.number().int(),
  starts_at_minute: z.number().int(),
  ends_at_minute: z.number().int(),
  availability_type: z.enum(['available', 'unavailable', 'preferred']),
  note: z.string().nullable().default(null),
});

export const backendTeachingAssignmentSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  academic_term_uuid: uuidSchema,
  teacher_uuid: uuidSchema,
  teacher_name: z.string(),
  subject_uuid: uuidSchema,
  subject_code: z.string(),
  subject_name: z.string(),
  target_type: z.enum(['section', 'learning_group']),
  target_uuid: uuidSchema,
  target_name: z.string(),
  meetings_per_week: z.number().int(),
  meeting_duration_minutes: z.number().int(),
  required_instructional_minutes: z.number().int().nullable().default(null),
  consecutive_periods: z.number().int(),
  required_room_type: z.string().nullable().default(null),
  preferred_room_uuid: uuidSchema.nullable().default(null),
  preferred_room_name: z.string().nullable().default(null),
  is_locked: z.boolean(),
});

export const backendTeacherLoadPolicySchema = z.object({
  policy_uuid: uuidSchema,
  code: z.string(),
  title: z.string(),
  policy_applies: z.boolean(),
  ordinary_daily_minutes: z.number().int(),
  ordinary_weekly_minutes: z.number().int(),
  overload_daily_ceiling_minutes: z.number().int(),
  overload_weekly_ceiling_minutes: z.number().int(),
  workday_minutes: z.number().int(),
  class_advising_daily_minutes: z.number().int(),
  source_reference: z.string(),
  source_url: z.string().url(),
  implementation_source_url: z.string().url(),
  reviewed_on: z.iso.date(),
  effective_from: z.iso.date(),
});

export const backendTeacherLoadLimitsSchema = z.object({
  teacher_uuid: uuidSchema,
  max_daily_minutes: z.number().int(),
  max_weekly_minutes: z.number().int(),
  overload_authorization_reference: z.string().nullable().default(null),
  policy_uuid: uuidSchema.nullable().default(null),
  policy_applies: z.boolean(),
});

export type BackendTeacherAvailability = z.infer<typeof backendTeacherAvailabilitySchema>;
export type BackendTeachingAssignment = z.infer<typeof backendTeachingAssignmentSchema>;
export type BackendTeacherLoadPolicy = z.infer<typeof backendTeacherLoadPolicySchema>;
export type BackendTeacherLoadLimits = z.infer<typeof backendTeacherLoadLimitsSchema>;
