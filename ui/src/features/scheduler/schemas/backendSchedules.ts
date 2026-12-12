import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendScheduleVersionSchema = z.object({
  version_uuid: uuidSchema,
  version_number: z.number().int(),
  status: z.enum([
    'draft',
    'under_review',
    'changes_requested',
    'approved',
    'published',
    'archived',
  ]),
  revision: z.number().int(),
  seed: z.number().int().nullable(),
  entry_count: z.number().int().nonnegative(),
  created_at: z.string(),
  // The API omits nullable fields when they are null (for example, a draft
  // schedule has not been published yet), so accept both representations.
  published_at: z.string().nullable().default(null),
  inputs_stale: z.boolean().optional(),
  inputs_unverified: z.boolean().optional(),
});

export const savedBrowserScheduleSchema = z.object({
  version_uuid: uuidSchema,
  version_number: z.number().int(),
  status: z.enum([
    'draft',
    'under_review',
    'changes_requested',
    'approved',
    'published',
    'archived',
  ]),
  revision: z.number().int(),
  entry_count: z.number().int().nonnegative(),
  created_at: z.string(),
  published_at: z.string().nullable().optional(),
});

export const backendScheduleEntrySchema = z.object({
  entry_uuid: uuidSchema,
  assignment_uuid: uuidSchema,
  meeting_index: z.number().int(),
  teacher_uuid: uuidSchema,
  teacher_name: z.string(),
  subject_uuid: uuidSchema,
  subject_code: z.string().min(1),
  subject_name: z.string(),
  target_uuid: uuidSchema,
  target_name: z.string(),
  room_uuid: uuidSchema,
  room_name: z.string(),
  time_slot_uuid: uuidSchema,
  day_of_week: z.number().int(),
  starts_at_minute: z.number().int(),
  ends_at_minute: z.number().int(),
  is_locked: z.boolean(),
});

export const backendScheduleEditOptionsSchema = z.object({
  time_slots: z.array(
    z.object({
      uuid: uuidSchema,
      day_of_week: z.number().int(),
      starts_at_minute: z.number().int(),
      ends_at_minute: z.number().int(),
      label: z.string(),
    }),
  ),
  rooms: z.array(
    z.object({
      uuid: uuidSchema,
      name: z.string(),
      code: z.string(),
      room_type: z.string(),
      capacity: z.number().int(),
    }),
  ),
});

export const backendScheduleEditHistorySchema = z.object({
  can_undo: z.boolean(),
  can_redo: z.boolean(),
  operations: z.array(
    z.object({
      operation_uuid: uuidSchema,
      operation_type: z.enum(['move', 'swap']),
      entry_count: z.number().int().min(1).max(2),
      is_applied: z.boolean(),
      is_superseded: z.boolean(),
      actor_display_name: z.string(),
      created_at: z.string(),
    }),
  ),
});

export const backendScheduleReviewSchema = z.object({
  review_uuid: uuidSchema,
  action: z.enum(['submitted', 'approved', 'changes_requested', 'published']),
  comment: z.string().nullable(),
  reviewer_display_name: z.string(),
  created_at: z.string(),
});

export const backendScheduleWorkflowSchema = z.object({
  version_uuid: uuidSchema,
  status: z.enum([
    'draft',
    'under_review',
    'changes_requested',
    'approved',
    'published',
    'archived',
  ]),
  revision: z.number().int(),
  published_at: z.string().nullable(),
});

export type BackendScheduleVersion = z.infer<typeof backendScheduleVersionSchema>;
export type SavedBrowserSchedule = z.infer<typeof savedBrowserScheduleSchema>;
export type BackendScheduleEntry = z.infer<typeof backendScheduleEntrySchema>;
export type BackendScheduleEditOptions = z.infer<typeof backendScheduleEditOptionsSchema>;
export type BackendScheduleEditHistory = z.infer<typeof backendScheduleEditHistorySchema>;
export type BackendScheduleReview = z.infer<typeof backendScheduleReviewSchema>;
export type BackendScheduleWorkflow = z.infer<typeof backendScheduleWorkflowSchema>;
