import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({
  requestApi: mocks.requestApi,
}));

import {
  archiveTeacher,
  listTeachers,
  listTeacherSpecializationOptions,
  saveTeacher,
  saveTeacherSpecializationsToBackend,
} from './teachersApi';

describe('backend teacher API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('requests the tenant-scoped teacher directory page', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { items: [], total: 0 },
    });

    await expect(
      listTeachers({
        schoolUuid: '10000000-0000-4000-8000-000000000001',
        search: 'Santos',
        page: 1,
        pageSize: 25,
      }),
    ).resolves.toEqual({ items: [], total: 0 });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/teachers?page=1&page_size=25&search=Santos',
      expect.anything(),
    );
  });

  it('uses the teacher UUID route for updates', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        uuid: '30000000-0000-4000-8000-000000000001',
        school_uuid: '10000000-0000-4000-8000-000000000001',
        department_uuid: null,
        employee_number: 'T-001',
        first_name: 'Alex',
        middle_name: null,
        last_name: 'Teacher',
        email: 'alex@example.test',
        photo_asset_uuid: null,
        is_active: true,
      },
    });

    await saveTeacher({
      schoolUuid: '10000000-0000-4000-8000-000000000001',
      teacherUuid: '30000000-0000-4000-8000-000000000001',
      departmentUuid: null,
      employeeNumber: 'T-001',
      firstName: 'Alex',
      middleName: null,
      lastName: 'Teacher',
      email: 'alex@example.test',
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/teachers/30000000-0000-4000-8000-000000000001',
      expect.anything(),
      expect.objectContaining({ method: 'PUT' }),
    );
  });

  it('archives a teacher through the backend', async () => {
    mocks.requestApi.mockResolvedValue({ success: true });

    await archiveTeacher(
      '10000000-0000-4000-8000-000000000001',
      '30000000-0000-4000-8000-000000000001',
    );

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/teachers/30000000-0000-4000-8000-000000000001',
      expect.anything(),
      { method: 'DELETE' },
    );
  });

  it('loads specialization options through the teacher UUID route', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: [
        {
          subject_uuid: '40000000-0000-4000-8000-000000000001',
          subject_code: 'MATH-7',
          subject_name: 'Mathematics 7',
          department_name: null,
          is_selected: true,
        },
      ],
    });

    await listTeacherSpecializationOptions(
      '10000000-0000-4000-8000-000000000001',
      '30000000-0000-4000-8000-000000000001',
    );

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/teachers/30000000-0000-4000-8000-000000000001/specializations',
      expect.anything(),
    );
  });

  it('saves specialization UUIDs without exposing internal identifiers', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        teacher_uuid: '30000000-0000-4000-8000-000000000001',
        subject_count: 1,
      },
    });

    await saveTeacherSpecializationsToBackend(
      '10000000-0000-4000-8000-000000000001',
      '30000000-0000-4000-8000-000000000001',
      ['40000000-0000-4000-8000-000000000001'],
    );

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/teachers/30000000-0000-4000-8000-000000000001/specializations',
      expect.anything(),
      expect.objectContaining({
        method: 'PUT',
        body: JSON.stringify({ subject_uuids: ['40000000-0000-4000-8000-000000000001'] }),
      }),
    );
  });
});
