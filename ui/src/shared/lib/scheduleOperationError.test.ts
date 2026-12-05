import { describe, expect, it } from 'vitest';
import {
  scheduleConflictMetadata,
  scheduleOperationError,
  scheduleOperationErrorMessage,
} from './scheduleOperationError';

const fallback = 'The timetable could not be updated.';

describe('scheduleOperationErrorMessage', () => {
  it.each([
    ['teacher', 'Teacher conflict:'],
    ['room', 'Room conflict:'],
    ['section', 'Section conflict:'],
    ['learning_group', 'Learning-group conflict:'],
  ])('classifies %s booking collisions without exposing database identifiers', (kind, prefix) => {
    const result = scheduleOperationErrorMessage(
      {
        code: '23P01',
        message: 'conflicting key value violates exclusion constraint',
        details: `Key (schedule_version_id, resource_kind, resource_id)=(42, ${kind}, 731) conflicts`,
      },
      fallback,
    );

    expect(result).toMatch(new RegExp(`^${prefix}`));
    expect(result).not.toContain('42');
    expect(result).not.toContain('731');
  });

  it.each([
    ['Teacher is unavailable for this time slot', 'Teacher availability conflict:'],
    ['Time slot is outside the section shift', 'Section shift conflict:'],
    ['Time slot is outside a learning-group member shift', 'Learning-group shift conflict:'],
    ['Room capacity is insufficient', 'Room capacity conflict:'],
    ['Room type does not satisfy the assignment requirement', 'Room type conflict:'],
    [
      'Time slot does not begin a valid consecutive block for the assignment',
      'Time-slot conflict:',
    ],
    ['Edit exceeds the teacher daily load limit', 'Teacher load conflict:'],
    ['The substitute is unavailable for this meeting', 'Teacher availability conflict:'],
    ['The substitute is not qualified for this subject', 'Teacher qualification conflict:'],
    ['The approved absence and substitute do not match this meeting', 'Absence conflict:'],
  ])('maps the database rule “%s” to a specific message', (message, prefix) => {
    expect(scheduleOperationErrorMessage({ code: '22023', message }, fallback)).toMatch(
      new RegExp(`^${prefix}`),
    );
  });

  it('distinguishes concurrent updates from scheduling conflicts', () => {
    expect(
      scheduleOperationErrorMessage(
        { code: '40001', message: 'The schedule changed in another session' },
        fallback,
      ),
    ).toMatch(/^Concurrent change:/);
  });

  it('retains only validated public conflict metadata for grid highlighting', () => {
    const error = scheduleOperationError(
      {
        code: '23P01',
        message: 'Teacher schedule conflict',
        details: JSON.stringify({
          conflict_kind: 'teacher',
          conflicting_entry_uuid: '10000000-0000-4000-8000-000000000001',
        }),
      },
      fallback,
    );

    expect(scheduleConflictMetadata(error)).toEqual({
      kind: 'teacher',
      conflictingEntryUuid: '10000000-0000-4000-8000-000000000001',
    });
  });

  it('rejects malformed UUIDs from backend conflict details', () => {
    expect(
      scheduleConflictMetadata({
        details: JSON.stringify({
          conflict_kind: 'room',
          conflicting_entry_uuid: 'internal-row-42',
        }),
      }),
    ).toEqual({ kind: 'room', conflictingEntryUuid: null });
  });

  it.each([
    [
      'The substitute has a schedule conflict',
      'Teacher conflict: The selected substitute already has another class during this time.',
    ],
    [
      'The replacement room has a schedule conflict',
      'Room conflict: The selected replacement room is already occupied during this time.',
    ],
  ])('maps substitution conflict “%s”', (message, expected) => {
    expect(scheduleOperationErrorMessage({ code: '23P01', message }, fallback)).toBe(expected);
  });

  it('identifies an existing exception for the same meeting and date', () => {
    expect(
      scheduleOperationErrorMessage(
        { code: '23505', message: 'An open exception already exists for this meeting and date' },
        fallback,
      ),
    ).toMatch(/^Existing exception conflict:/);
  });

  it('uses a safe fallback for unknown backend errors', () => {
    expect(
      scheduleOperationErrorMessage(
        {
          code: 'XX000',
          message: 'unexpected failure for internal record 981',
          details: 'private table app.schedule_resource_bookings',
        },
        fallback,
      ),
    ).toBe(fallback);
  });
});
