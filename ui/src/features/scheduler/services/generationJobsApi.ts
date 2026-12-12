import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import { generationSettingsSchema, type GenerationSettings } from '../schemas/generation';
import {
  backendEnqueuedSchedulingJobSchema,
  backendFinalizedSchedulingJobSchema,
  backendSchedulingJobPreviewSchema,
  backendSchedulingJobSchema,
  type BackendEnqueuedSchedulingJob,
  type BackendFinalizedSchedulingJob,
  type BackendSchedulingJob,
  type BackendSchedulingJobPreview,
} from '../schemas/backendGenerationJobs';

const listResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendSchedulingJobSchema),
});
const enqueueResponseSchema = z.object({
  success: z.literal(true),
  data: backendEnqueuedSchedulingJobSchema,
});
const cancelResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({
    job_uuid: z.string().uuid(),
    status: z.string(),
    cancel_requested_at: z.string(),
  }),
});
const previewResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendSchedulingJobPreviewSchema),
});
const finalizeResponseSchema = z.object({
  success: z.literal(true),
  data: backendFinalizedSchedulingJobSchema,
});

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listGenerationJobs(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<BackendSchedulingJob[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/generation-jobs`,
    listResponseSchema,
  );
  return response.data;
}

export async function enqueueGenerationJob(
  schoolUuid: string,
  academicTermUuid: string,
  rawSettings: GenerationSettings,
  options?: { advanced: boolean; idempotencyKey: string },
): Promise<BackendEnqueuedSchedulingJob> {
  const settings = generationSettingsSchema.parse(rawSettings);
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/generation-jobs`,
    enqueueResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({
        idempotency_key: options?.idempotencyKey ?? crypto.randomUUID(),
        ...(options && { use_advanced_solver: options.advanced }),
        seed: settings.seed,
        time_limit_ms: settings.time_limit_ms,
        baseline_schedule_version_uuid: settings.base_schedule_version_uuid,
        regeneration_scope: settings.regeneration_scope,
        scope_resource_uuid: settings.scope_resource_uuid,
      }),
    },
  );
  return response.data;
}

export async function cancelGenerationJob(schoolUuid: string, jobUuid: string): Promise<void> {
  await requestApi(`/schools/${schoolUuid}/generation-jobs/${jobUuid}`, cancelResponseSchema, {
    method: 'DELETE',
  });
}

export async function getGenerationJobPreview(
  schoolUuid: string,
  jobUuid: string,
  page = 1,
): Promise<BackendSchedulingJobPreview[]> {
  const params = new URLSearchParams({ page: String(page), page_size: '50' });
  const response = await requestApi(
    `/schools/${schoolUuid}/generation-jobs/${jobUuid}/preview?${params.toString()}`,
    previewResponseSchema,
  );
  return response.data;
}

export async function finalizeGenerationJob(
  schoolUuid: string,
  jobUuid: string,
): Promise<BackendFinalizedSchedulingJob> {
  const response = await requestApi(
    `/schools/${schoolUuid}/generation-jobs/${jobUuid}/finalize`,
    finalizeResponseSchema,
    { method: 'POST' },
  );
  return response.data;
}
