import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({
  requestApi: mocks.requestApi,
}));

import { archiveResource, listDepartments, saveSection } from './resourcesApi';

describe('backend resource API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('builds a bounded, encoded department page request', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { items: [], total: 0 },
    });

    await expect(
      listDepartments({
        schoolUuid: '10000000-0000-4000-8000-000000000001',
        search: 'Math & Science',
        page: 2,
        pageSize: 25,
      }),
    ).resolves.toEqual({ items: [], total: 0 });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/departments?page=2&page_size=25&search=Math+%26+Science',
      expect.anything(),
    );
  });

  it('uses UUID routes and JSON bodies for section mutations', async () => {
    const gradeUuid = '30000000-0000-4000-8000-000000000001';
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        uuid: '20000000-0000-4000-8000-000000000001',
        school_uuid: '10000000-0000-4000-8000-000000000001',
        school_year_uuid: '10000000-0000-4000-8000-000000000002',
        code: 'GRADE-7-A',
        name: 'Grade 7 - A',
        grade_level: 7,
        grade_level_uuid: gradeUuid,
        student_count: 40,
        is_active: true,
      },
    });

    await saveSection({
      schoolUuid: '10000000-0000-4000-8000-000000000001',
      resourceUuid: null,
      schoolYearUuid: '10000000-0000-4000-8000-000000000002',
      code: 'GRADE-7-A',
      name: 'Grade 7 - A',
      gradeLevelUuid: gradeUuid,
      studentCount: 40,
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/sections',
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/sections',
      expect.anything(),
      expect.objectContaining({
        body: JSON.stringify({
          school_year_uuid: '10000000-0000-4000-8000-000000000002',
          code: 'GRADE-7-A',
          name: 'Grade 7 - A',
          grade_level_uuid: gradeUuid,
          student_count: 40,
        }),
      }),
    );
  });

  it('archives through the plural UUID collection route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true });

    await archiveResource(
      'rooms',
      '10000000-0000-4000-8000-000000000001',
      '40000000-0000-4000-8000-000000000001',
    );

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/rooms/40000000-0000-4000-8000-000000000001',
      expect.anything(),
      { method: 'DELETE' },
    );
  });
});
