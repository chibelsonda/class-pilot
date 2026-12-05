import { describe, expect, it } from 'vitest';
import { emptyOrUuidSchema, requiredUuidSchema } from './identifiers';

describe('requiredUuidSchema', () => {
  it.each([undefined, '', 'not-a-uuid'])('uses the supplied form message for %s', (value) => {
    const result = requiredUuidSchema('Select a teacher').safeParse(value);

    expect(result.success).toBe(false);
    if (!result.success) {
      expect(result.error.issues[0]?.message).toBe('Select a teacher');
    }
  });
});

describe('emptyOrUuidSchema', () => {
  it('allows an unselected optional value', () => {
    expect(emptyOrUuidSchema('Select a valid option').safeParse('').success).toBe(true);
  });

  it('uses the supplied message for a stale option value', () => {
    const result = emptyOrUuidSchema('Select a valid option').safeParse('stale-option');

    expect(result.success).toBe(false);
    if (!result.success) {
      expect(result.error.issues[0]?.message).toBe('Select a valid option');
    }
  });
});
