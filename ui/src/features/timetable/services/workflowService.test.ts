import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ update: vi.fn() }));

vi.mock('./workflowApi', () => ({ updateScheduleEntry: mocks.update }));

import { updateScheduleEntry } from './workflowService';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const scheduleVersionUuid = '20000000-0000-4000-8000-000000000001';
const entryUuid = '30000000-0000-4000-8000-000000000001';
const timeSlotUuid = '40000000-0000-4000-8000-000000000001';
const roomUuid = '50000000-0000-4000-8000-000000000001';

describe('timetable workflow API', () => {
  beforeEach(() =>
    mocks.update.mockReset().mockResolvedValue({ entry_uuid: entryUuid, revision: 4 }),
  );

  it('delegates UUID-only schedule edits to the local backend API', async () => {
    await expect(
      updateScheduleEntry(schoolUuid, scheduleVersionUuid, 3, entryUuid, {
        time_slot_uuid: timeSlotUuid,
        room_uuid: roomUuid,
      }),
    ).resolves.toEqual({ entry_uuid: entryUuid, revision: 4 });

    expect(mocks.update).toHaveBeenCalledWith({
      schoolUuid,
      scheduleVersionUuid,
      expectedRevision: 3,
      entryUuid,
      timeSlotUuid,
      roomUuid,
    });
  });
});
