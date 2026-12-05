import { describe, expect, it } from 'vitest';
import { resourceFormSchema } from './resource';

describe('resource form schema', () => {
  it('normalizes a valid section', () => {
    const result = resourceFormSchema.parse({
      kind: 'sections',
      name: 'Rizal',
      code: '',
      department_uuid: null,
      required_room_type: '',
      color: '#047857',
      grade_level: '10',
      student_count: '42',
      room_type: '',
      capacity: 40,
    });
    expect(result.grade_level).toBe(10);
    expect(result.student_count).toBe(42);
  });

  it('allows every internal resource code to be generated', () => {
    for (const kind of ['departments', 'subjects', 'sections', 'rooms'] as const) {
      const result = resourceFormSchema.safeParse({
        kind,
        name: kind === 'rooms' ? 'Room 101' : kind === 'sections' ? 'Rizal' : 'Mathematics',
        code: '',
        department_uuid: null,
        required_room_type: '',
        color: '#047857',
        grade_level: 7,
        student_count: 40,
        room_type: kind === 'rooms' ? 'Classroom' : '',
        capacity: 40,
      });
      expect(result.success).toBe(true);
    }
  });

  it('requires room types while allowing room codes to be generated', () => {
    const result = resourceFormSchema.safeParse({
      kind: 'rooms',
      name: 'Room 1',
      code: '',
      department_uuid: null,
      required_room_type: '',
      color: '#047857',
      grade_level: 7,
      student_count: 0,
      room_type: '',
      capacity: 40,
    });
    expect(result.success).toBe(false);
    if (!result.success) {
      expect(result.error.issues.map((issue) => issue.path[0])).toEqual(['room_type']);
    }
  });

  it('rejects invalid public UUID references', () => {
    const result = resourceFormSchema.safeParse({
      kind: 'subjects',
      name: 'Mathematics',
      code: 'MATH',
      department_uuid: 'not-a-uuid',
      required_room_type: '',
      color: '#2563EB',
      grade_level: 7,
      student_count: 0,
      room_type: '',
      capacity: 40,
    });
    expect(result.success).toBe(false);
  });
});
