import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  archiveSchedulingPolicy,
  assignSchedulingPolicy,
  listSchedulingPolicies,
  saveSchedulingPolicy,
} from './policiesApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '30000000-0000-4000-8000-000000000001';
const policyUuid = '40000000-0000-4000-8000-000000000001';
const values = {
  name: 'Balanced',
  optimization_preset: 'balanced' as const,
  max_consecutive_periods: 3,
  minimize_teacher_gaps_weight: 70,
  minimize_section_gaps_weight: 70,
  distribute_subjects_weight: 80,
  minimize_room_transfers_weight: 40,
  preferred_periods_weight: 60,
  reduce_consecutive_weight: 60,
  designated_rooms_weight: 50,
  balance_early_late_weight: 35,
  preserve_existing_weight: 90,
};

describe('backend scheduling-policy API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists policies through the UUID tenant route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await expect(listSchedulingPolicies(schoolUuid, termUuid)).resolves.toEqual([]);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/academic-terms/${termUuid}/scheduling-policies`,
      expect.anything(),
    );
  });

  it('uses POST and snake_case fields for a new policy', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: { uuid: policyUuid } });

    await expect(saveSchedulingPolicy({ schoolUuid, policyUuid: null, values })).resolves.toBe(
      policyUuid,
    );
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/scheduling-policies`,
      expect.anything(),
      expect.objectContaining({ method: 'POST', body: JSON.stringify(values) }),
    );
  });

  it('assigns and archives through UUID routes', async () => {
    mocks.requestApi.mockResolvedValue({ success: true });

    await assignSchedulingPolicy(schoolUuid, termUuid, policyUuid);
    await archiveSchedulingPolicy(schoolUuid, policyUuid);

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/academic-terms/${termUuid}/scheduling-policies/${policyUuid}`,
      expect.anything(),
      { method: 'PUT' },
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/scheduling-policies/${policyUuid}`,
      expect.anything(),
      { method: 'DELETE' },
    );
  });
});
