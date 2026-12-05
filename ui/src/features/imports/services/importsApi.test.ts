import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import { importSchoolData, listImportJobs } from './importsApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';

describe('backend imports API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists import history through the tenant UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await expect(listImportJobs(schoolUuid)).resolves.toEqual([]);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/imports`,
      expect.anything(),
    );
  });

  it('validates the resource type and submits rows through the backend contract', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        job_uuid: '20000000-0000-4000-8000-000000000001',
        status: 'completed',
        row_count: 1,
        imported_count: 1,
        error_count: 0,
        errors: [],
      },
    });

    await expect(
      importSchoolData({
        schoolUuid,
        schoolYearUuid: null,
        resourceType: 'departments',
        fileName: 'departments.csv',
        rows: [{ name: 'Science', code: 'SCI' }],
      }),
    ).resolves.toMatchObject({ imported_count: 1 });
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/imports`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
  });
});
