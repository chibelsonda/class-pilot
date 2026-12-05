import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendTeacherAccountLinkOptionSchema = z.object({
  membership_uuid: uuidSchema,
  display_name: z.string().min(1),
  email: z.string().email(),
  is_linked_to_teacher: z.boolean(),
  linked_teacher_uuid: uuidSchema.nullable(),
  linked_teacher_name: z.string().nullable(),
});

export const backendTeacherPortalContextSchema = z.object({
  teacher_uuid: uuidSchema,
  teacher_name: z.string().min(1),
  employee_number: z.string().nullable(),
  department_name: z.string().nullable(),
  max_daily_minutes: z.number().int().positive(),
  max_weekly_minutes: z.number().int().positive(),
  academic_term_uuid: uuidSchema.nullable(),
  academic_term_name: z.string().nullable(),
  schedule_version_uuid: uuidSchema.nullable(),
  version_number: z.number().int().positive().nullable(),
  published_at: z.string().nullable(),
  weekly_minutes: z.number().int().nonnegative(),
  subject_count: z.number().int().nonnegative(),
  target_count: z.number().int().nonnegative(),
});

export const backendTeacherPortalScheduleEntrySchema = z.object({
  entry_uuid: uuidSchema,
  assignment_uuid: uuidSchema,
  meeting_index: z.number().int().nonnegative(),
  subject_uuid: uuidSchema,
  subject_code: z.string(),
  subject_name: z.string(),
  target_uuid: uuidSchema,
  target_name: z.string(),
  room_uuid: uuidSchema,
  room_name: z.string(),
  time_slot_uuid: uuidSchema,
  day_of_week: z.number().int().min(1).max(6),
  starts_at_minute: z.number().int().min(0).max(1439),
  ends_at_minute: z.number().int().min(1).max(1440),
});

export const backendTeacherPortalAvailabilitySchema = z.object({
  availability_uuid: uuidSchema,
  day_of_week: z.number().int().min(1).max(6),
  starts_at_minute: z.number().int().min(0).max(1439),
  ends_at_minute: z.number().int().min(1).max(1440),
  availability_type: z.enum(['available', 'unavailable', 'preferred']),
  note: z.string().nullable(),
});

export const backendTeacherAbsenceSchema = z.object({
  absence_uuid: uuidSchema,
  academic_term_uuid: uuidSchema,
  absence_date: z.string(),
  category: z.enum(['sick', 'personal', 'official_business', 'emergency', 'other']),
  reason: z.string(),
  status: z.enum(['pending', 'approved', 'rejected', 'cancelled']),
  review_note: z.string().nullable(),
  created_at: z.string(),
  reviewed_at: z.string().nullable(),
});

export const backendEffectiveDailyScheduleSchema = z.object({
  entry_uuid: uuidSchema,
  exception_uuid: uuidSchema.nullable(),
  assignment_status: z.enum([
    'regular',
    'substituted_out',
    'substitution',
    'room_changed',
    'cancelled',
  ]),
  subject_code: z.string(),
  subject_name: z.string(),
  target_name: z.string(),
  original_teacher_name: z.string(),
  effective_teacher_name: z.string().nullable(),
  room_name: z.string(),
  starts_at_minute: z.number().int().min(0).max(1439),
  ends_at_minute: z.number().int().min(1).max(1440),
});

export const backendTeacherAccountLinkResponseSchema = z.object({
  teacher_uuid: uuidSchema,
  membership_uuid: uuidSchema.nullable(),
  display_name: z.string().nullable(),
  email: z.string().email().nullable(),
});

export const backendTeacherPortalAvailabilityMutationSchema = z.object({
  availability_uuid: uuidSchema,
});

export const backendTeacherAbsenceMutationSchema = z.object({
  absence_uuid: uuidSchema,
  status: z.enum(['pending', 'approved', 'rejected', 'cancelled']),
});
