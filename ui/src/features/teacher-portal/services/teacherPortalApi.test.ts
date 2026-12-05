import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  getTeacherPortalContext,
  listTeacherAvailability,
  submitTeacherAbsence,
} from './teacherPortalApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '10000000-0000-4000-8000-000000000003';

describe('backend teacher portal API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('reads a nullable personal context through the school UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: null });

    await expect(getTeacherPortalContext(schoolUuid)).resolves.toBeNull();
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/teacher-portal/context`,
      expect.anything(),
    );
  });

  it('parses availability and submits absence data without internal identifiers', async () => {
    mocks.requestApi.mockResolvedValueOnce({ success: true, data: [] }).mockResolvedValueOnce({
      success: true,
      data: {
        absence_uuid: '20000000-0000-4000-8000-000000000001',
        status: 'pending',
      },
    });

    await expect(listTeacherAvailability(schoolUuid, termUuid)).resolves.toEqual([]);
    await submitTeacherAbsence(schoolUuid, {
      absence_date: '2027-01-10',
      category: 'personal',
      reason: 'Family appointment',
    });

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/teacher-portal/absences`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
  });
});
