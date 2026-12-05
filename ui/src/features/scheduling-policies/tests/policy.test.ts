import { describe, expect, it } from 'vitest';
import { policyPresetValues, schedulingPolicySchema } from '../schemas/policy';

describe('scheduling policy validation', () => {
  it('accepts a complete balanced profile', () => {
    expect(
      schedulingPolicySchema.parse({
        name: 'Balanced SY 2026–2027',
        optimization_preset: 'balanced',
        max_consecutive_periods: 4,
        ...policyPresetValues.balanced,
      }),
    ).toMatchObject({ optimization_preset: 'balanced', max_consecutive_periods: 4 });
  });

  it('rejects weights outside the supported range', () => {
    const result = schedulingPolicySchema.safeParse({
      name: 'Invalid profile',
      optimization_preset: 'custom',
      max_consecutive_periods: 4,
      ...policyPresetValues.balanced,
      preferred_periods_weight: 101,
    });

    expect(result.success).toBe(false);
  });
});
