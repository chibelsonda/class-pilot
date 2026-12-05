import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  getPlatformOverview,
  hasPlatformAccess,
  listPlatformSchools,
  listPlatformSubscriptionPlans,
  reviewBillingRequest,
  updatePlatformSchoolStatus,
} from './platformApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const requestUuid = 'b0000000-0000-4000-8000-000000000001';

describe('backend platform API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('uses the platform context and administrator-only overview routes', async () => {
    mocks.requestApi
      .mockResolvedValueOnce({
        success: true,
        data: {
          administrator_uuid: '90000000-0000-4000-8000-000000000003',
          is_platform_administrator: true,
        },
      })
      .mockResolvedValueOnce({
        success: true,
        data: {
          active_school_count: 1,
          suspended_school_count: 0,
          trialing_subscription_count: 1,
          active_subscription_count: 0,
          read_only_subscription_count: 0,
          pending_billing_request_count: 0,
        },
      });

    await expect(hasPlatformAccess()).resolves.toBe(true);
    await expect(getPlatformOverview()).resolves.toMatchObject({
      active_school_count: 1,
    });
    expect(mocks.requestApi).toHaveBeenNthCalledWith(1, '/platform/context', expect.anything());
    expect(mocks.requestApi).toHaveBeenNthCalledWith(2, '/platform/overview', expect.anything());
  });

  it('keeps administrator mutations and school records on UUID-only routes', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: [
        {
          plan_uuid: 'a0000000-0000-4000-8000-000000000001',
          code: 'starter',
          name: 'Starter',
          description: null,
          currency: 'PHP',
          monthly_price_minor: null,
          annual_price_minor: null,
          trial_days: 0,
          is_active: true,
          entitlements: {},
        },
      ],
    });
    await expect(listPlatformSubscriptionPlans()).resolves.toHaveLength(1);

    mocks.requestApi.mockResolvedValue({ success: true, data: [] });
    await listPlatformSchools();
    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/platform/schools?search=&page=1&page_size=100',
      expect.anything(),
    );

    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { school_uuid: schoolUuid, status: 'suspended' },
    });
    await updatePlatformSchoolStatus({ school_uuid: schoolUuid, status: 'suspended' });
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/platform/schools/${schoolUuid}/status`,
      expect.anything(),
      expect.objectContaining({ method: 'PATCH' }),
    );

    mocks.requestApi.mockResolvedValue({ success: true, data: {} });
    await reviewBillingRequest({
      request_uuid: requestUuid,
      decision: 'rejected',
      period_ends_at: '',
      grace_days: 7,
      external_reference: '',
      review_notes: 'The submitted request needs verification.',
    });
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/platform/billing-requests/${requestUuid}/review`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
  });
});
