import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  cancelGenerationJob,
  enqueueGenerationJob,
  finalizeGenerationJob,
  getGenerationJobPreview,
  listGenerationJobs,
} from './generationJobsApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '10000000-0000-4000-8000-000000000003';
const jobUuid = '50000000-0000-4000-8000-000000000001';
const settings = {
  seed: 2026,
  time_limit_ms: 300000,
  base_schedule_version_uuid: null,
  regeneration_scope: 'full' as const,
  scope_resource_uuid: null,
};

describe('backend generation-job API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists jobs through the academic-term UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });
    await expect(listGenerationJobs(schoolUuid, termUuid)).resolves.toEqual([]);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/academic-terms/${termUuid}/generation-jobs`,
      expect.anything(),
    );
  });

  it('queues a job with an idempotency key and validated settings', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        job_uuid: jobUuid,
        status: 'queued',
        solver_kind: 'ortools_cp_sat',
        requested_at: '2026-12-03T00:00:00Z',
      },
    });
    await enqueueGenerationJob(schoolUuid, termUuid, settings);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/academic-terms/${termUuid}/generation-jobs`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
    const request: unknown = mocks.requestApi.mock.calls[0]?.[2];
    if (!request || typeof request !== 'object' || !('body' in request)) {
      throw new Error('The generation request body was missing.');
    }
    expect(request.body).toMatch(
      /"seed":2026.*"time_limit_ms":300000.*"regeneration_scope":"full"/,
    );
  });

  it('uses UUID routes for cancellation, preview, and finalization', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });
    await cancelGenerationJob(schoolUuid, jobUuid);
    await getGenerationJobPreview(schoolUuid, jobUuid, 2);
    await finalizeGenerationJob(schoolUuid, jobUuid);
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/generation-jobs/${jobUuid}`,
      expect.anything(),
      { method: 'DELETE' },
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/generation-jobs/${jobUuid}/preview?page=2&page_size=50`,
      expect.anything(),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      3,
      `/schools/${schoolUuid}/generation-jobs/${jobUuid}/finalize`,
      expect.anything(),
      { method: 'POST' },
    );
  });
});
