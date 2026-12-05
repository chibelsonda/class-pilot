import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  getScheduleEditHistory,
  listScheduleReviews,
  restoreScheduleEdit,
  swapScheduleEntries,
  transitionScheduleVersion,
  updateScheduleEntry,
} from './workflowApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const versionUuid = '60000000-0000-4000-8000-000000000001';
const firstEntryUuid = '70000000-0000-4000-8000-000000000001';
const secondEntryUuid = '70000000-0000-4000-8000-000000000002';
const roomUuid = '80000000-0000-4000-8000-000000000001';
const timeSlotUuid = '90000000-0000-4000-8000-000000000001';

describe('backend timetable workflow API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('moves an entry with an optimistic revision and UUID fields', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { entry_uuid: firstEntryUuid, revision: 4, operation_uuid: null },
    });

    await updateScheduleEntry({
      schoolUuid,
      scheduleVersionUuid: versionUuid,
      expectedRevision: 3,
      entryUuid: firstEntryUuid,
      timeSlotUuid,
      roomUuid,
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/entries/${firstEntryUuid}`,
      expect.anything(),
      expect.objectContaining({
        method: 'PUT',
        body: JSON.stringify({
          expected_revision: 3,
          time_slot_uuid: timeSlotUuid,
          room_uuid: roomUuid,
        }),
      }),
    );
  });

  it('uses explicit UUID routes for swap, restore, and workflow transitions', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: {} });

    await swapScheduleEntries({
      schoolUuid,
      scheduleVersionUuid: versionUuid,
      expectedRevision: 3,
      firstEntryUuid,
      secondEntryUuid,
    });
    await restoreScheduleEdit({
      schoolUuid,
      scheduleVersionUuid: versionUuid,
      expectedRevision: 4,
      direction: 'undo',
    });
    await transitionScheduleVersion({
      schoolUuid,
      scheduleVersionUuid: versionUuid,
      expectedRevision: 5,
      action: 'submit_review',
      comment: '',
    });

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/entries/${firstEntryUuid}/swap`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/edit-history/undo`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      3,
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/workflow`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('loads review and edit history through the version boundary', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await getScheduleEditHistory(schoolUuid, versionUuid);
    await listScheduleReviews(schoolUuid, versionUuid);

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/edit-history`,
      expect.anything(),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/reviews`,
      expect.anything(),
    );
  });
});
