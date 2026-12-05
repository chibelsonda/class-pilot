import { describe, expect, it } from 'vitest';
import { parseCsv } from './csv';

describe('parseCsv', () => {
  it('parses quoted commas and normalizes headers', () => {
    const result = parseCsv('First Name,Notes\r\nJuan,"Math, Science"');
    expect(result.headers).toEqual(['first_name', 'notes']);
    expect(result.rows[0]).toEqual({ first_name: 'Juan', notes: 'Math, Science' });
  });

  it('rejects duplicate normalized headers', () => {
    expect(() => parseCsv('School Code,school-code\nA,B')).toThrow('unique');
  });
});
