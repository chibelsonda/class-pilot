import { describe, expect, it } from 'vitest';
import { suggestBusinessCode, suggestSystemCode } from './businessCode';

describe('suggestBusinessCode', () => {
  it('normalizes a human-readable name', () => {
    expect(suggestBusinessCode('Science & Technology')).toBe('SCIENCE-TECHNOLOGY');
  });

  it('removes diacritics and surrounding separators', () => {
    expect(suggestBusinessCode('  Español / Filipino  ')).toBe('ESPANOL-FILIPINO');
  });

  it('respects the entity code limit', () => {
    expect(suggestBusinessCode('Senior High School Afternoon', 12)).toBe('SENIOR-HIGH');
  });

  it('builds lowercase platform configuration codes', () => {
    expect(suggestSystemCode('Regional Enterprise Plan')).toBe('regional_enterprise_plan');
  });
});
