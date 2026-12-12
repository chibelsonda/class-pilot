import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';
import { DEFAULT_SCHEDULING_POLICY } from './types';

const daySchema = z.union([
  z.literal(1),
  z.literal(2),
  z.literal(3),
  z.literal(4),
  z.literal(5),
  z.literal(6),
]);

const rangeShape = {
  start_minute: z
    .number()
    .int()
    .min(0)
    .max(1439)
    .multipleOf(15, 'Start time must use a 15-minute increment'),
  end_minute: z
    .number()
    .int()
    .min(1)
    .max(1440)
    .multipleOf(15, 'End time must use a 15-minute increment'),
};

const availabilitySchema = z
  .object({ ...rangeShape, day: daySchema })
  .refine((range) => range.start_minute < range.end_minute, 'Start time must be before end time');

const weightSchema = z.number().int().min(0).max(100);

export const schedulingPolicySchema = z.object({
  optimization_preset: z.enum([
    'balanced',
    'teacher_friendly',
    'section_friendly',
    'room_efficient',
    'minimal_changes',
    'custom',
  ]),
  max_consecutive_periods: z.number().int().min(1).max(12),
  minimize_teacher_gaps_weight: weightSchema,
  minimize_section_gaps_weight: weightSchema,
  distribute_subjects_weight: weightSchema,
  minimize_room_transfers_weight: weightSchema,
  preferred_periods_weight: weightSchema,
  reduce_consecutive_weight: weightSchema,
  designated_rooms_weight: weightSchema,
  balance_early_late_weight: weightSchema,
  preserve_existing_weight: weightSchema,
});

export const schedulingProblemSchema = z.object({
  schema_version: z.literal(1),
  school_uuid: uuidSchema,
  school_year_uuid: uuidSchema,
  academic_term_uuid: uuidSchema,
  input_revision: z.number().int().nonnegative().optional(),
  seed: z.number().int(),
  time_limit_ms: z.number().int().min(50).max(300_000),
  policy: schedulingPolicySchema.default(DEFAULT_SCHEDULING_POLICY),
  teachers: z.array(
    z.object({
      uuid: uuidSchema,
      display_name: z.string().trim().min(1),
      qualified_subject_uuids: z.array(uuidSchema),
      availability: z.array(availabilitySchema),
      preferred_availability: z.array(availabilitySchema).default([]),
      max_daily_minutes: z.number().int().positive(),
      max_weekly_minutes: z.number().int().positive(),
    }),
  ),
  rooms: z.array(
    z.object({
      uuid: uuidSchema,
      name: z.string().trim().min(1),
      room_type: z.string().trim().min(1),
      capacity: z.number().int().positive(),
      availability: z.array(availabilitySchema),
    }),
  ),
  time_slots: z.array(
    z
      .object({ ...rangeShape, uuid: uuidSchema, day: daySchema, is_instructional: z.boolean() })
      .extend({ shift_uuid: uuidSchema })
      .refine(
        (range) => range.start_minute < range.end_minute,
        'Start time must be before end time',
      ),
  ),
  assignments: z.array(
    z.object({
      uuid: uuidSchema,
      teacher_uuid: uuidSchema,
      subject_uuid: uuidSchema,
      subject_code: z.string().trim().min(1),
      subject_name: z.string().trim().min(1),
      section_uuid: uuidSchema,
      section_resource_uuids: z.array(uuidSchema).min(1),
      allowed_time_slot_uuids: z.array(uuidSchema).min(1),
      section_name: z.string().trim().min(1),
      student_count: z.number().int().positive(),
      required_room_type: z.string().trim().min(1).nullable(),
      preferred_room_uuid: uuidSchema.nullable().default(null),
      meetings_per_week: z.number().int().min(1).max(12),
      meeting_duration_minutes: z
        .number()
        .int()
        .min(15)
        .max(240)
        .multipleOf(15, 'Meeting duration must use a 15-minute increment'),
      consecutive_periods: z.number().int().min(1).max(6).default(1),
    }),
  ),
  locked_entries: z.array(
    z.object({
      uuid: uuidSchema,
      assignment_uuid: uuidSchema,
      meeting_index: z.number().int().min(0),
      time_slot_uuid: uuidSchema,
      room_uuid: uuidSchema,
      is_locked: z.literal(true),
      persisted_is_locked: z.boolean().default(true),
    }),
  ),
});
