import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  listShifts: vi.fn(),
  listTimeSlots: vi.fn(),
}));

vi.mock('@/features/scheduling-inputs/services/schedulingInputsService', () => ({
  listShifts: mocks.listShifts,
  listTimeSlots: mocks.listTimeSlots,
}));

import { listConfiguredTermTimeSlots } from './timetableTimeSlots';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '20000000-0000-4000-8000-000000000001';
const activeShiftUuid = '30000000-0000-4000-8000-000000000001';
const inactiveShiftUuid = '30000000-0000-4000-8000-000000000002';

describe('listConfiguredTermTimeSlots', () => {
  beforeEach(() => {
    mocks.listShifts.mockReset();
    mocks.listTimeSlots.mockReset();
  });

  it('loads active slots from active shifts only', async () => {
    mocks.listShifts.mockResolvedValue([
      { uuid: activeShiftUuid, is_active: true },
      { uuid: inactiveShiftUuid, is_active: false },
    ]);
    mocks.listTimeSlots.mockResolvedValue([
      {
        uuid: '40000000-0000-4000-8000-000000000001',
        is_active: true,
        starts_at_minute: 420,
        ends_at_minute: 480,
      },
      {
        uuid: '40000000-0000-4000-8000-000000000002',
        is_active: false,
        starts_at_minute: 480,
        ends_at_minute: 540,
      },
    ]);

    await expect(listConfiguredTermTimeSlots(schoolUuid, termUuid)).resolves.toEqual([
      expect.objectContaining({
        uuid: '40000000-0000-4000-8000-000000000001',
        is_active: true,
      }),
    ]);
    expect(mocks.listShifts).toHaveBeenCalledWith(schoolUuid, termUuid);
    expect(mocks.listTimeSlots).toHaveBeenCalledOnce();
    expect(mocks.listTimeSlots).toHaveBeenCalledWith(schoolUuid, activeShiftUuid);
  });
});
