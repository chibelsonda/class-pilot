import { describe, expect, it } from 'vitest';
import { finalizeGenerationJobSchema } from './generationJob';

describe('finalizeGenerationJobSchema', () => {
  it('requires an explicit staged-result review confirmation', () => {
    const result = finalizeGenerationJobSchema.safeParse({ confirm: false });

    expect(result.success).toBe(false);
    if (!result.success) {
      expect(result.error.issues[0]?.message).toBe('Confirm that you reviewed the solver result');
    }
  });

  it('accepts an explicit confirmation', () => {
    expect(finalizeGenerationJobSchema.safeParse({ confirm: true }).success).toBe(true);
  });
});
