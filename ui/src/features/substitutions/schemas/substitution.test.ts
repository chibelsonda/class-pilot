import { describe, expect, it } from 'vitest';
import { absenceReviewSchema, scheduleExceptionSchema } from './substitution';

describe('substitution schemas', () => {
  it('requires a review note for rejection', () => {
    expect(absenceReviewSchema.safeParse({ decision: 'rejected', review_note: '' }).success).toBe(
      false,
    );
  });

  it('requires an approved absence and substitute for a substitution', () => {
    const result = scheduleExceptionSchema.safeParse({
      occurrence_date: '2026-12-02',
      exception_type: 'substitution',
      entry_uuid: '11111111-1111-4111-8111-111111111111',
      absence_uuid: '',
      substitute_teacher_uuid: '',
      replacement_room_uuid: '',
      reason: 'Teacher is unavailable.',
    });
    expect(result.success).toBe(false);
  });

  it('accepts a cancellation without replacement resources', () => {
    const result = scheduleExceptionSchema.safeParse({
      occurrence_date: '2026-12-02',
      exception_type: 'cancellation',
      entry_uuid: '11111111-1111-4111-8111-111111111111',
      absence_uuid: '',
      substitute_teacher_uuid: '',
      replacement_room_uuid: '',
      reason: 'School activity conflict.',
    });
    expect(result.success).toBe(true);
  });

  it('prompts the user to select a timetable meeting', () => {
    const result = scheduleExceptionSchema.safeParse({
      occurrence_date: '2026-12-02',
      exception_type: 'cancellation',
      entry_uuid: '',
      absence_uuid: '',
      substitute_teacher_uuid: '',
      replacement_room_uuid: '',
      reason: 'School activity conflict.',
    });

    expect(result.error?.flatten().fieldErrors.entry_uuid).toEqual(['Select a timetable meeting']);
  });
});
