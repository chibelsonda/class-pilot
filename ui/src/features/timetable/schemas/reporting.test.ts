import { describe, expect, it } from 'vitest';
import { reportOptionsSchema } from './reporting';

describe('reportOptionsSchema', () => {
  it('accepts an empty comparison or a UUID', () => {
    expect(reportOptionsSchema.safeParse({ comparison_version_uuid: '' }).success).toBe(true);
    expect(
      reportOptionsSchema.safeParse({
        comparison_version_uuid: '11111111-1111-4111-8111-111111111111',
      }).success,
    ).toBe(true);
  });

  it('rejects an invalid version identifier', () => {
    const result = reportOptionsSchema.safeParse({ comparison_version_uuid: 'version-2' });

    expect(result.success).toBe(false);
    expect(result.error?.flatten().fieldErrors.comparison_version_uuid).toEqual([
      'Select a valid schedule version',
    ]);
  });
});
