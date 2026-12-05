import { describe, expect, it } from 'vitest';
import {
  clockTimeToMinute,
  minuteToClockTime,
  personalAvailabilitySchema,
  teacherAccountLinkSchema,
  teacherAbsenceSchema,
} from './portal';

describe('teacher portal schemas', () => {
  it('converts clock values without timezone assumptions', () => {
    expect(clockTimeToMinute('07:30')).toBe(450);
    expect(minuteToClockTime(450)).toBe('07:30');
  });

  it('rejects a reversed availability window', () => {
    const result = personalAvailabilitySchema.safeParse({
      day_of_week: 1,
      starts_at: '10:00',
      ends_at: '09:00',
      availability_type: 'preferred',
      note: '',
    });
    expect(result.success).toBe(false);
  });

  it('accepts quarter-hour availability boundaries and rejects other minutes', () => {
    expect(
      personalAvailabilitySchema.safeParse({
        day_of_week: 1,
        starts_at: '07:15',
        ends_at: '08:45',
        availability_type: 'preferred',
        note: '',
      }).success,
    ).toBe(true);

    expect(
      personalAvailabilitySchema.safeParse({
        day_of_week: 1,
        starts_at: '07:10',
        ends_at: '08:45',
        availability_type: 'preferred',
        note: '',
      }).success,
    ).toBe(false);
  });

  it('requires an ISO date and meaningful absence reason', () => {
    expect(
      teacherAbsenceSchema.safeParse({
        absence_date: 'not-a-date',
        category: 'sick',
        reason: 'x',
      }).success,
    ).toBe(false);
  });

  it('uses a user-facing message for a stale account option', () => {
    const result = teacherAccountLinkSchema.safeParse({ membership_uuid: 'stale-option' });

    expect(result.error?.flatten().fieldErrors.membership_uuid).toEqual([
      'Select a valid school member',
    ]);
  });
});
