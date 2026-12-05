import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  getNotificationCenter,
  getNotificationPreferences,
  markNotificationsRead,
  saveNotificationPreferences,
} from './notificationsApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const notificationUuid = '20000000-0000-4000-8000-000000000001';

describe('backend notifications API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('reads the notification center and marks a notification read through UUID routes', async () => {
    mocks.requestApi
      .mockResolvedValueOnce({ success: true, data: { unread_count: 1, notifications: [] } })
      .mockResolvedValueOnce({ success: true, data: { unread_count: 0 } });

    await expect(getNotificationCenter(schoolUuid)).resolves.toEqual({
      unread_count: 1,
      notifications: [],
    });
    await expect(markNotificationsRead(schoolUuid, notificationUuid)).resolves.toBe(0);

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/notifications?limit=20&unread_only=false`,
      expect.anything(),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/notifications/read`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('validates preference values and uses the backend preference route', async () => {
    const values = {
      schedule_submitted: true,
      schedule_approved: true,
      schedule_changes_requested: false,
      schedule_published: true,
      email_enabled: false,
    };
    mocks.requestApi.mockResolvedValue({ success: true, data: values });

    await expect(getNotificationPreferences(schoolUuid)).resolves.toEqual(values);
    await expect(saveNotificationPreferences(schoolUuid, values)).resolves.toEqual(values);
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/notification-preferences`,
      expect.anything(),
      expect.objectContaining({ method: 'PUT', body: JSON.stringify(values) }),
    );
  });
});
