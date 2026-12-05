import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  cancelBillingRequest,
  getSchoolSubscription,
  listBillingRequests,
  listSubscriptionPlans,
  requestSubscriptionChange,
} from './subscriptionsApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const planUuid = 'a0000000-0000-4000-8000-000000000001';
const requestUuid = 'b0000000-0000-4000-8000-000000000001';

describe('backend subscriptions API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('loads plans, subscription state, and billing requests through UUID routes', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });
    await expect(listSubscriptionPlans()).resolves.toEqual([]);
    await expect(listBillingRequests(schoolUuid)).resolves.toEqual([]);
    expect(mocks.requestApi).toHaveBeenNthCalledWith(1, '/subscriptions/plans', expect.anything());
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/billing-requests`,
      expect.anything(),
    );

    mocks.requestApi.mockResolvedValue({ success: true, data: {} });
    await getSchoolSubscription(schoolUuid);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/subscription`,
      expect.anything(),
    );
  });

  it('creates and cancels manual billing requests with public UUIDs', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { request_uuid: requestUuid, status: 'pending' },
    });
    await requestSubscriptionChange(schoolUuid, {
      plan_uuid: planUuid,
      billing_interval: 'annual',
      notes: 'Please review this request.',
    });
    await cancelBillingRequest(schoolUuid, requestUuid);
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/billing-requests`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/billing-requests/${requestUuid}`,
      expect.anything(),
      { method: 'DELETE' },
    );
  });
});
