import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ save: vi.fn(), get: vi.fn() }));

vi.mock('./notificationsApi', () => ({
  saveNotificationPreferences: mocks.save,
  getNotificationPreferences: mocks.get,
}));

import { getNotificationPreferences, saveNotificationPreferences } from './notificationsService';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const preferences = {
  schedule_submitted: true,
  schedule_approved: true,
  schedule_changes_requested: false,
  schedule_published: true,
  email_enabled: true,
};

describe('notification preferences API', () => {
  beforeEach(() => {
    mocks.save.mockReset().mockResolvedValue(preferences);
    mocks.get.mockReset().mockResolvedValue(preferences);
  });

  it('saves explicit email opt-in through the local backend API', async () => {
    await expect(saveNotificationPreferences(schoolUuid, preferences)).resolves.toEqual(
      preferences,
    );
    expect(mocks.save).toHaveBeenCalledWith(schoolUuid, preferences);
  });

  it('loads preferences through the local backend API', async () => {
    await expect(getNotificationPreferences(schoolUuid)).resolves.toEqual(preferences);
    expect(mocks.get).toHaveBeenCalledWith(schoolUuid);
  });
});
