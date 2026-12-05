import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({
  requestApi: mocks.requestApi,
}));

import { getReadiness } from './readinessApi';

describe('backend scheduling-readiness API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('loads readiness through public UUID routes', async () => {
    const schoolUuid = '10000000-0000-4000-8000-000000000001';
    const academicTermUuid = '10000000-0000-4000-8000-000000000003';
    const result = [
      {
        code: 'no_shifts',
        severity: 'error',
        entity_type: 'academic_term',
        entity_uuid: academicTermUuid,
        message: 'Add at least one active schedule shift.',
      },
    ];
    mocks.requestApi.mockResolvedValue({ success: true, data: result });

    await expect(getReadiness(schoolUuid, academicTermUuid)).resolves.toEqual(result);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/scheduling-readiness`,
      expect.anything(),
    );
  });
});
