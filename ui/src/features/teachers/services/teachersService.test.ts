import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ list: vi.fn(), upload: vi.fn() }));
vi.mock('./teachersApi', () => ({ listTeachers: mocks.list, uploadTeacherPhoto: mocks.upload }));

import { listAllTeachers, listTeachers, uploadTeacherPhoto } from './teachersService';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const teacher = {
  uuid: '30000000-0000-4000-8000-000000000001',
  school_uuid: schoolUuid,
  department_uuid: null,
  employee_number: 'T-001',
  first_name: 'Alex',
  middle_name: null,
  last_name: 'Santos',
  email: 'alex@example.test',
  photo_asset_uuid: null,
  is_active: true,
};

beforeEach(() => {
  mocks.list.mockReset().mockResolvedValue({ items: [teacher], total: 1 });
  mocks.upload.mockReset().mockResolvedValue('60000000-0000-4000-8000-000000000001');
});

describe('teacher service', () => {
  it('delegates directory reads to the local backend API and does not create photo URLs', async () => {
    await expect(
      listTeachers({ school_uuid: schoolUuid, page: 1, page_size: 10 }),
    ).resolves.toEqual({
      teachers: [{ ...teacher, photo_url: null }],
      total: 1,
    });
    expect(mocks.list).toHaveBeenCalledWith({
      schoolUuid,
      search: undefined,
      page: 1,
      pageSize: 10,
    });
  });

  it('loads all teacher pages through the backend API', async () => {
    mocks.list
      .mockResolvedValueOnce({
        items: Array.from({ length: 100 }, (_, index) => ({
          ...teacher,
          uuid: `${teacher.uuid.slice(0, -2)}${String(index).padStart(2, '0')}`,
        })),
        total: 101,
      })
      .mockResolvedValueOnce({ items: [teacher], total: 101 });
    await expect(listAllTeachers(schoolUuid)).resolves.toHaveLength(101);
    expect(mocks.list).toHaveBeenCalledTimes(2);
  });

  it('uploads a teacher photo through the local backend API', async () => {
    const file = new File(['photo'], 'photo.png', { type: 'image/png' });
    await expect(uploadTeacherPhoto(schoolUuid, teacher.uuid, file)).resolves.toBe(
      '60000000-0000-4000-8000-000000000001',
    );
    expect(mocks.upload).toHaveBeenCalledWith(schoolUuid, teacher.uuid, file);
  });
});
