import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  listRooms: vi.fn(),
  listSections: vi.fn(),
  listTeachers: vi.fn(),
}));

vi.mock('@/features/rooms/services/roomsApi', () => ({
  listRooms: mocks.listRooms,
}));
vi.mock('@/features/sections/services/sectionsApi', () => ({
  listSections: mocks.listSections,
}));
vi.mock('@/features/teachers/services/teachersService', () => ({
  listTeachers: mocks.listTeachers,
}));

import { listScheduleViewOptions } from './scheduleViewOptions';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const schoolYearUuid = '20000000-0000-4000-8000-000000000001';

beforeEach(() => {
  mocks.listRooms.mockReset();
  mocks.listSections.mockReset();
  mocks.listTeachers.mockReset();
});

describe('schedule view options', () => {
  it('loads every active teacher page and sorts display labels', async () => {
    mocks.listTeachers
      .mockResolvedValueOnce({
        teachers: [
          {
            uuid: '30000000-0000-4000-8000-000000000001',
            school_uuid: schoolUuid,
            department_uuid: null,
            employee_number: 'T-002',
            first_name: 'Zoe',
            middle_name: null,
            last_name: 'Reyes',
            email: null,
            is_active: true,
          },
        ],
        total: 101,
      })
      .mockResolvedValueOnce({
        teachers: [
          {
            uuid: '30000000-0000-4000-8000-000000000002',
            school_uuid: schoolUuid,
            department_uuid: null,
            employee_number: 'T-001',
            first_name: 'Alex',
            middle_name: null,
            last_name: 'Santos',
            email: null,
            is_active: true,
          },
        ],
        total: 101,
      });

    const result = await listScheduleViewOptions('teacher', schoolUuid, schoolYearUuid);

    expect(mocks.listTeachers).toHaveBeenNthCalledWith(
      2,
      expect.objectContaining({ page: 2, page_size: 100 }),
    );
    expect(result.map((option) => option.label)).toEqual(['Alex Santos', 'Zoe Reyes']);
  });

  it('maps only active rooms to public UUID options', async () => {
    mocks.listRooms.mockResolvedValue({
      items: [
        {
          uuid: '40000000-0000-4000-8000-000000000001',
          school_uuid: schoolUuid,
          code: 'ROOM-1',
          name: 'Room 1',
          room_type: 'regular',
          capacity: 40,
          is_active: true,
        },
        {
          uuid: '40000000-0000-4000-8000-000000000002',
          school_uuid: schoolUuid,
          code: 'ROOM-2',
          name: 'Room 2',
          room_type: 'regular',
          capacity: 40,
          is_active: false,
        },
      ],
      total: 2,
    });

    const result = await listScheduleViewOptions('room', schoolUuid, schoolYearUuid);

    expect(result).toEqual([
      {
        uuid: '40000000-0000-4000-8000-000000000001',
        label: 'Room 1',
        detail: 'ROOM-1 · regular · 40 seats',
      },
    ]);
  });
});
