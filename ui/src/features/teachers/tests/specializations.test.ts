import { describe, expect, it } from 'vitest';
import { teacherSpecializationsSchema } from '../schemas/specializations';

describe('teacher specialization validation', () => {
  it('requires at least one qualified subject', () => {
    expect(teacherSpecializationsSchema.safeParse({ subject_uuids: [] }).success).toBe(false);
  });

  it('accepts valid subject UUIDs', () => {
    expect(
      teacherSpecializationsSchema.safeParse({
        subject_uuids: ['20000000-0000-4000-8000-000000000001'],
      }).success,
    ).toBe(true);
  });

  it('uses a user-facing message for a stale subject option', () => {
    const result = teacherSpecializationsSchema.safeParse({ subject_uuids: ['stale-option'] });

    expect(result.error?.flatten().fieldErrors.subject_uuids).toEqual([
      'Select a valid qualified subject',
    ]);
  });
});
