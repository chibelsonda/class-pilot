import { describe, expect, it } from 'vitest';
import { validateImportRows } from './import';

describe('import row validation', () => {
  it('accepts a valid section row with an automatically generated code', () => {
    expect(
      validateImportRows('sections', [
        { code: '', name: 'Rizal', grade_level: '7', student_count: '40' },
      ]),
    ).toEqual([]);
  });

  it('reports the physical CSV row and field', () => {
    const errors = validateImportRows('rooms', [
      { code: '', name: 'Room 1', room_type: 'Standard', capacity: '40' },
    ]);
    expect(errors[0]).toMatchObject({ row_number: 2, field_name: 'code' });
  });
});
