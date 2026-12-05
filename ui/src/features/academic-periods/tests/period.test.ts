import { describe, expect, it } from 'vitest';
import { periodFormSchema } from '../schemas/period';

describe('academic period schema', () => {
  it('accepts a valid school year', () => {
    const result = periodFormSchema.parse({
      kind: 'school-years',
      name: 'SY 2027–2028',
      starts_on: '2027-06-01',
      ends_on: '2028-03-31',
      sequence: 1,
      is_active: false,
    });
    expect(result.name).toBe('SY 2027–2028');
  });

  it('rejects an end date before the start date', () => {
    const result = periodFormSchema.safeParse({
      kind: 'academic-terms',
      name: 'Second Semester',
      starts_on: '2027-01-01',
      ends_on: '2026-10-31',
      sequence: 2,
      is_active: false,
    });
    expect(result.success).toBe(false);
  });
});
