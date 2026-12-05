import { z } from 'zod';
import { uuidSchema, type UUID } from '@/shared/schemas/identifiers';
import type { ScheduleGenerationJobApiRow } from '@/shared/types/database';
import { generationSettingsSchema, type GenerationSettings } from '../schemas/generation';
import type { BackendSchedulingJobPreview } from '../schemas/backendGenerationJobs';
import * as generationJobsApi from './generationJobsApi';

const statusSchema = z.enum([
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

export const scheduleGenerationJobSchema: z.ZodType<ScheduleGenerationJobApiRow> = z
  .object({
    job_uuid: uuidSchema,
    status: statusSchema,
    solver_kind: z.literal('ortools_cp_sat'),
    seed: z.number().int(),
    time_limit_ms: z.number().int().min(1000).max(300000),
    regeneration_scope: z.enum(['full', 'teacher', 'section']),
    baseline_schedule_version_uuid: uuidSchema.nullable(),
    scope_resource_uuid: uuidSchema.nullable(),
    attempt_count: z.number().int().nonnegative(),
    failure_code: z
      .string()
      .regex(/^[a-z][a-z0-9_]{1,63}$/)
      .nullable(),
    schedule_version_uuid: uuidSchema.nullable(),
    result_metrics: metricsSchema,
    cancel_requested_at: z.string().nullable(),
    started_at: z.string().nullable(),
    completed_at: z.string().nullable(),
    requested_at: z.string().min(1),
  })
  .strict();

export async function listGenerationJobs(
  schoolUuid: UUID,
  academicTermUuid: UUID,
): Promise<ScheduleGenerationJobApiRow[]> {
  return generationJobsApi.listGenerationJobs(schoolUuid, academicTermUuid);
}

export async function enqueueGenerationJob(
  schoolUuid: UUID,
  academicTermUuid: UUID,
  rawSettings: GenerationSettings,
): ReturnType<typeof generationJobsApi.enqueueGenerationJob> {
  const settings = generationSettingsSchema.parse(rawSettings);
  return generationJobsApi.enqueueGenerationJob(schoolUuid, academicTermUuid, settings);
}

export async function cancelGenerationJob(schoolUuid: UUID, jobUuid: UUID): Promise<void> {
  await generationJobsApi.cancelGenerationJob(schoolUuid, jobUuid);
}

export async function getGenerationJobPreview(
  schoolUuid: UUID,
  jobUuid: UUID,
  page = 1,
): Promise<BackendSchedulingJobPreview[]> {
  return generationJobsApi.getGenerationJobPreview(schoolUuid, jobUuid, page);
}

export async function finalizeGenerationJob(
  schoolUuid: UUID,
  jobUuid: UUID,
): ReturnType<typeof generationJobsApi.finalizeGenerationJob> {
  return generationJobsApi.finalizeGenerationJob(schoolUuid, jobUuid);
}
