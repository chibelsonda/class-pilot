import { describe, expect, it } from 'vitest';
import { safeInternalRedirect } from './redirect';

describe('safeInternalRedirect', () => {
  it('keeps an internal invitation path', () => {
    expect(safeInternalRedirect('/onboarding#claim_code=abc')).toBe('/onboarding#claim_code=abc');
  });

  it('rejects absolute, protocol-relative, and backslash redirects', () => {
    expect(safeInternalRedirect('https://example.test')).toBeNull();
    expect(safeInternalRedirect('//example.test/path')).toBeNull();
    expect(safeInternalRedirect('/\\example.test')).toBeNull();
  });
});
