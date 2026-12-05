import { describe, expect, it } from 'vitest';
import { memberLifecycleSchema } from './member';

describe('memberLifecycleSchema', () => {
  it('accepts one or more supported school roles', () => {
    expect(
      memberLifecycleSchema.parse({
        role_codes: ['principal', 'school_scheduler'],
        status: 'active',
      }),
    ).toEqual({ role_codes: ['principal', 'school_scheduler'], status: 'active' });
  });

  it('requires at least one role', () => {
    expect(memberLifecycleSchema.safeParse({ role_codes: [], status: 'suspended' }).success).toBe(
      false,
    );
  });

  it('rejects unsupported statuses', () => {
    expect(
      memberLifecycleSchema.safeParse({ role_codes: ['viewer'], status: 'removed' }).success,
    ).toBe(false);
  });
});
