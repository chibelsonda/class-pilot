import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendGradeLevelSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  grade_number: z.number().int(),
  label: z.string(),
  stage: z.enum(['junior_high', 'senior_high']),
  is_active: z.boolean(),
  archived_at: z.string().nullable(),
});

export const backendCurriculumSchema = z.object({
  curriculum_uuid: uuidSchema,
  school_uuid: uuidSchema,
  name: z.string(),
  description: z.string().nullable(),
  curriculum_is_active: z.boolean(),
  archived_at: z.string().nullable(),
  version_uuid: uuidSchema,
  version_label: z.string(),
  effective_from: z.string().nullable(),
  effective_to: z.string().nullable(),
  verification_status: z.enum(['sample', 'unverified', 'pending_review', 'verified']),
  policy_reference: z.string().nullable(),
  version_is_active: z.boolean(),
  requirement_count: z.number().int().nonnegative(),
});

export const backendCurriculumRequirementSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  version_uuid: uuidSchema,
  subject_uuid: uuidSchema,
  subject_code: z.string(),
  subject_name: z.string(),
  grade_level_uuid: uuidSchema,
  grade_number: z.number().int(),
  required_instructional_minutes: z.number().int(),
  meetings_per_week: z.number().int(),
  meeting_duration_minutes: z.number().int(),
  consecutive_periods: z.number().int(),
  required_room_type: z.string().nullable(),
});

export const backendLearningGroupSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  school_year_uuid: uuidSchema,
  academic_term_uuid: uuidSchema.nullable(),
  name: z.string(),
  code: z.string(),
  group_type: z.enum(['elective', 'subgroup', 'cross_section', 'combined']),
  is_active: z.boolean(),
  section_uuids: z.array(uuidSchema),
  section_names: z.array(z.string()),
});
