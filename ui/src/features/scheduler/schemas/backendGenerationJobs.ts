import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

const generationStatusSchema = z.enum([
  'queued',
  'leased',
  'result_ready',
  'completed',
  'infeasible',
  'timed_out',
  'cancelled',
  'failed',
]);

const metricsSchema = z
  .object({
    elapsed_ms: z.number().nonnegative().optional(),
    explored_nodes: z.number().int().nonnegative().optional(),
    objective_value: z.number().optional(),
  })
  .strict();

export const backendSchedulingJobSchema = z
  .object({
    job_uuid: uuidSchema,
    status: generationStatusSchema,
    solver_kind: z.literal('ortools_cp_sat'),
    seed: z.number().int(),
    time_limit_ms: z.number().int().min(1000).max(300000),
    expected_meeting_count: z.number().int().positive().optional(),
    regeneration_scope: z.enum(['full', 'teacher', 'section']),
    baseline_schedule_version_uuid: uuidSchema.nullable(),
    scope_resource_uuid: uuidSchema.nullable(),
    attempt_count: z.number().int().nonnegative(),
    failure_code: z.string().nullable(),
    schedule_version_uuid: uuidSchema.nullable(),
    result_metrics: metricsSchema,
    cancel_requested_at: z.string().nullable(),
    started_at: z.string().nullable(),
    completed_at: z.string().nullable(),
    requested_at: z.string(),
    inputs_stale: z.boolean().optional(),
  })
  .strict();

export const backendEnqueuedSchedulingJobSchema = z
  .object({
    job_uuid: uuidSchema,
    status: generationStatusSchema,
    solver_kind: z.literal('ortools_cp_sat'),
    requested_at: z.string(),
  })
  .strict();

export const backendSchedulingJobPreviewSchema = z
  .object({
    job_uuid: uuidSchema,
    assignment_uuid: uuidSchema,
    meeting_index: z.number().int().nonnegative(),
    teacher_uuid: uuidSchema,
    teacher_name: z.string().min(1),
    subject_uuid: uuidSchema,
    subject_code: z.string().min(1),
    subject_name: z.string().min(1),
    target_type: z.enum(['section', 'learning_group']),
    target_uuid: uuidSchema,
    target_name: z.string().min(1),
    room_uuid: uuidSchema,
    room_name: z.string().min(1),
    time_slot_uuid: uuidSchema,
    day_of_week: z.number().int().min(1).max(6),
    starts_at_minute: z.number().int().min(0).max(1439),
    ends_at_minute: z.number().int().min(1).max(1440),
    is_locked: z.boolean(),
    total_count: z.number().int().nonnegative(),
  })
  .strict();

export const backendFinalizedSchedulingJobSchema = z
  .object({
    job_uuid: uuidSchema,
    status: z.literal('completed'),
    schedule_version_uuid: uuidSchema,
    version_number: z.number().int().positive(),
  })
  .strict();

export type BackendSchedulingJob = z.infer<typeof backendSchedulingJobSchema>;
export type BackendEnqueuedSchedulingJob = z.infer<typeof backendEnqueuedSchedulingJobSchema>;
export type BackendSchedulingJobPreview = z.infer<typeof backendSchedulingJobPreviewSchema>;
export type BackendFinalizedSchedulingJob = z.infer<typeof backendFinalizedSchedulingJobSchema>;
