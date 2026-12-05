import { describe, expect, it } from 'vitest';
import { notificationPreferencesSchema } from './preferences';

describe('notificationPreferencesSchema', () => {
  it('accepts explicit boolean preferences', () => {
    expect(
      notificationPreferencesSchema.parse({
        schedule_submitted: true,
        schedule_approved: false,
        schedule_changes_requested: true,
        schedule_published: false,
        email_enabled: true,
      }),
    ).toEqual({
      schedule_submitted: true,
      schedule_approved: false,
      schedule_changes_requested: true,
      schedule_published: false,
      email_enabled: true,
    });
  });

  it('rejects missing preference values', () => {
    expect(() => notificationPreferencesSchema.parse({ schedule_submitted: true })).toThrow();
  });
});
