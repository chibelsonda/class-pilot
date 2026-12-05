import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  enqueue: vi.fn(),
  list: vi.fn(),
  preview: vi.fn(),
}));

vi.mock('./generationJobsApi', () => ({
  enqueueGenerationJob: mocks.enqueue,
  listGenerationJobs: mocks.list,
  getGenerationJobPreview: mocks.preview,
}));

import {
  enqueueGenerationJob,
  getGenerationJobPreview,
  listGenerationJobs,
} from './generationJobsService';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '20000000-0000-4000-8000-000000000001';
const jobUuid = '30000000-0000-4000-8000-000000000001';

describe('generation job service', () => {
  beforeEach(() => {
    mocks.enqueue.mockReset().mockResolvedValue({
      job_uuid: jobUuid,
      status: 'queued',
      solver_kind: 'ortools_cp_sat',
      requested_at: '2026-12-02T00:00:00.000Z',
    });
    mocks.list.mockReset().mockResolvedValue([]);
    mocks.preview.mockReset().mockResolvedValue([]);
  });

  it('delegates UUID-addressed settings to the local backend API', async () => {
    const settings = {
      seed: 2026,
      time_limit_ms: 300000,
      base_schedule_version_uuid: null,
      regeneration_scope: 'full' as const,
      scope_resource_uuid: null,
    };

    await expect(enqueueGenerationJob(schoolUuid, termUuid, settings)).resolves.toMatchObject({
      job_uuid: jobUuid,
    });
    expect(mocks.enqueue).toHaveBeenCalledWith(schoolUuid, termUuid, settings);
  });

  it('delegates listing and preview through the backend API', async () => {
    await listGenerationJobs(schoolUuid, termUuid);
    await getGenerationJobPreview(schoolUuid, jobUuid, 2);

    expect(mocks.list).toHaveBeenCalledWith(schoolUuid, termUuid);
    expect(mocks.preview).toHaveBeenCalledWith(schoolUuid, jobUuid, 2);
  });
});
