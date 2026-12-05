import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({
  requestApi: mocks.requestApi,
}));

import { archiveShift, listShifts, saveTimeSlot } from './schedulingInputsApi';

describe('backend scheduling-input API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists shifts through the term UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await expect(
      listShifts('10000000-0000-4000-8000-000000000001', '10000000-0000-4000-8000-000000000003'),
    ).resolves.toEqual([]);

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/academic-terms/10000000-0000-4000-8000-000000000003/schedule-shifts',
      expect.anything(),
    );
  });

  it('saves a time slot with explicit minute fields', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { uuid: '40000000-0000-4000-8000-000000000001' },
    });

    await saveTimeSlot({
      schoolUuid: '10000000-0000-4000-8000-000000000001',
      shiftUuid: '50000000-0000-4000-8000-000000000001',
      timeSlotUuid: null,
      dayOfWeek: 1,
      sequence: 1,
      label: 'Period 1',
      startsAtMinute: 420,
      endsAtMinute: 465,
      slotType: 'instructional',
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/schedule-shifts/50000000-0000-4000-8000-000000000001/time-slots',
      expect.anything(),
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({
          day_of_week: 1,
          sequence: 1,
          label: 'Period 1',
          starts_at_minute: 420,
          ends_at_minute: 465,
          slot_type: 'instructional',
        }),
      }),
    );
  });

  it('archives a shift through its public UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true });

    await archiveShift(
      '10000000-0000-4000-8000-000000000001',
      '50000000-0000-4000-8000-000000000001',
    );

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/schedule-shifts/50000000-0000-4000-8000-000000000001',
      expect.anything(),
      { method: 'DELETE' },
    );
  });
});
