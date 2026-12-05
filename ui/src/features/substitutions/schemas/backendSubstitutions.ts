import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendManagedTeacherAbsenceSchema = z.object({
  absence_uuid: uuidSchema,
  teacher_uuid: uuidSchema,
  teacher_name: z.string().min(1),
  academic_term_uuid: uuidSchema,
  academic_term_name: z.string().min(1),
  absence_date: z.string(),
  category: z.enum(['sick', 'personal', 'official_business', 'emergency', 'other']),
  reason: z.string(),
  status: z.enum(['pending', 'approved', 'rejected', 'cancelled']),
  review_note: z.string().nullable(),
  created_at: z.string(),
  reviewed_at: z.string().nullable(),
});

export const backendPublishedEntryForDateSchema = z.object({
  entry_uuid: uuidSchema,
  teacher_uuid: uuidSchema,
  teacher_name: z.string(),
  subject_uuid: uuidSchema,
  subject_code: z.string(),
  subject_name: z.string(),
  target_uuid: uuidSchema,
  target_name: z.string(),
  room_uuid: uuidSchema,
  room_name: z.string(),
  starts_at_minute: z.number().int(),
  ends_at_minute: z.number().int(),
  approved_absence_uuid: uuidSchema.nullable(),
  open_exception_uuid: uuidSchema.nullable(),
  open_exception_status: z.string().nullable(),
});

export const backendSubstituteRecommendationSchema = z.object({
  teacher_uuid: uuidSchema,
  teacher_name: z.string(),
  department_name: z.string().nullable(),
  projected_daily_minutes: z.number().int().nonnegative(),
  max_daily_minutes: z.number().int().positive(),
  recommendation_score: z.number().int().nonnegative(),
});

export const backendScheduleExceptionSchema = z.object({
  exception_uuid: uuidSchema,
  occurrence_date: z.string(),
  exception_type: z.enum(['substitution', 'room_change', 'cancellation']),
  status: z.enum(['pending', 'approved', 'rejected', 'cancelled']),
  subject_name: z.string(),
  target_name: z.string(),
  starts_at_minute: z.number().int(),
  ends_at_minute: z.number().int(),
  original_teacher_name: z.string(),
  substitute_teacher_name: z.string().nullable(),
  original_room_name: z.string(),
  replacement_room_name: z.string().nullable(),
  reason: z.string(),
  review_note: z.string().nullable(),
  created_at: z.string(),
  reviewed_at: z.string().nullable(),
});

export const backendSubstitutionMutationSchema = z.object({
  exception_uuid: uuidSchema,
  status: z.enum(['pending', 'approved', 'rejected', 'cancelled']),
});

export const backendAbsenceReviewSchema = z.object({
  absence_uuid: uuidSchema,
  status: z.enum(['pending', 'approved', 'rejected', 'cancelled']),
  reviewed_at: z.string(),
});

export const backendScheduleExceptionReviewSchema = z.object({
  exception_uuid: uuidSchema,
  status: z.enum(['pending', 'approved', 'rejected', 'cancelled']),
  reviewed_at: z.string(),
});
