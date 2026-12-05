import { describe, expect, it } from 'vitest';
import {
  assignmentFormSchema,
  availabilityFormSchema,
  minuteToTime,
  shiftFormSchema,
  teacherLoadSchema,
  timeToMinute,
} from '../schemas/input';

describe('scheduling input schemas', () => {
  it('round-trips form times', () => {
    expect(timeToMinute('07:30')).toBe(450);
    expect(minuteToTime(450)).toBe('07:30');
  });

  it('rejects a reversed shift range', () => {
    expect(
      shiftFormSchema.safeParse({
        name: 'Morning',
        code: 'AM',
        starts_at: '12:00',
        ends_at: '07:00',
        section_uuids: ['342c2d0d-9750-4e3f-b705-a36f07ce8534'],
      }).success,
    ).toBe(false);
  });

  it('accepts only quarter-hour boundaries for scheduling times', () => {
    const valid = shiftFormSchema.safeParse({
      name: 'Morning',
      code: 'AM',
      starts_at: '07:15',
      ends_at: '08:45',
      section_uuids: ['342c2d0d-9750-4e3f-b705-a36f07ce8534'],
    });
    const invalid = shiftFormSchema.safeParse({
      name: 'Morning',
      code: 'AM',
      starts_at: '07:10',
      ends_at: '08:45',
      section_uuids: ['342c2d0d-9750-4e3f-b705-a36f07ce8534'],
    });

    expect(valid.success).toBe(true);
    expect(invalid.error?.flatten().fieldErrors.starts_at).toEqual([
      'Use 15-minute increments (:00, :15, :30, or :45)',
    ]);
  });

  it('allows the shift code to be generated from its name', () => {
    expect(
      shiftFormSchema.safeParse({
        name: 'Morning',
        code: '',
        starts_at: '07:00',
        ends_at: '12:00',
        section_uuids: ['342c2d0d-9750-4e3f-b705-a36f07ce8534'],
      }).success,
    ).toBe(true);
  });

  it('requires weekly load to cover the daily limit', () => {
    expect(
      teacherLoadSchema.safeParse({
        teacher_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
        max_daily_minutes: 360,
        max_weekly_minutes: 300,
        policy_applies: true,
        overload_authorization_reference: '',
      }).success,
    ).toBe(false);
  });

  it('requires authorization for a public-school teaching overload', () => {
    const withoutAuthorization = teacherLoadSchema.safeParse({
      teacher_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
      max_daily_minutes: 420,
      max_weekly_minutes: 2100,
      policy_applies: true,
      overload_authorization_reference: '',
    });
    const authorized = teacherLoadSchema.safeParse({
      teacher_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
      max_daily_minutes: 420,
      max_weekly_minutes: 2100,
      policy_applies: true,
      overload_authorization_reference: 'Synthetic approval 2026-001',
    });

    expect(withoutAuthorization.error?.flatten().fieldErrors).toMatchObject({
      overload_authorization_reference: ['Enter the approved overload authorization reference'],
    });
    expect(authorized.success).toBe(true);
  });

  it('enforces the public-school absolute teaching ceiling', () => {
    const result = teacherLoadSchema.safeParse({
      teacher_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
      max_daily_minutes: 481,
      max_weekly_minutes: 2100,
      policy_applies: true,
      overload_authorization_reference: 'Synthetic approval 2026-002',
    });

    expect(result.error?.flatten().fieldErrors.max_daily_minutes).toEqual([
      'DepEd public-school teaching load cannot exceed 480 minutes per day',
    ]);
  });

  it('validates a complete teaching assignment', () => {
    expect(
      assignmentFormSchema.safeParse({
        teacher_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
        subject_uuid: 'c9a55a78-5505-4e96-a7b6-5dce1ef25049',
        target_type: 'section',
        target_uuid: '76054f4f-72cf-478a-a9ce-37b545825e1e',
        meetings_per_week: 5,
        meeting_duration_minutes: 60,
        required_instructional_minutes: 300,
        consecutive_periods: 1,
        required_room_type: '',
        preferred_room_uuid: null,
        is_locked: false,
      }).success,
    ).toBe(true);
  });

  it('allows only 45- or 60-minute teaching assignments', () => {
    const baseAssignment = {
      teacher_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
      subject_uuid: 'c9a55a78-5505-4e96-a7b6-5dce1ef25049',
      target_type: 'section' as const,
      target_uuid: '76054f4f-72cf-478a-a9ce-37b545825e1e',
      meetings_per_week: 5,
      required_instructional_minutes: 300,
      consecutive_periods: 1,
      required_room_type: '',
      preferred_room_uuid: null,
      is_locked: false,
    };

    expect(
      assignmentFormSchema.safeParse({ ...baseAssignment, meeting_duration_minutes: 45 }).success,
    ).toBe(true);
    expect(
      assignmentFormSchema.safeParse({ ...baseAssignment, meeting_duration_minutes: 60 }).success,
    ).toBe(true);
    expect(
      assignmentFormSchema.safeParse({ ...baseAssignment, meeting_duration_minutes: 48 }).success,
    ).toBe(false);
  });

  it('uses field-specific messages for required selections', () => {
    const availability = availabilityFormSchema.safeParse({
      teacher_uuid: '',
      day_of_week: 1,
      starts_at: '07:00',
      ends_at: '12:00',
      availability_type: 'available',
      note: '',
    });
    const assignment = assignmentFormSchema.safeParse({
      teacher_uuid: '',
      subject_uuid: '',
      target_type: 'section',
      target_uuid: '',
      meetings_per_week: 5,
      meeting_duration_minutes: 60,
      required_instructional_minutes: 300,
      consecutive_periods: 1,
      required_room_type: '',
      preferred_room_uuid: null,
      is_locked: false,
    });

    expect(availability.error?.flatten().fieldErrors.teacher_uuid).toEqual(['Select a teacher']);
    expect(assignment.error?.flatten().fieldErrors).toMatchObject({
      teacher_uuid: ['Select a teacher'],
      subject_uuid: ['Select a subject'],
      target_uuid: ['Select a section or learning group'],
    });
  });
});
