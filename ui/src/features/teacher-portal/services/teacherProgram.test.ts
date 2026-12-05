import { describe, expect, it } from 'vitest';
import { buildTeacherProgramCsv } from './teacherProgram';

describe('teacher program report', () => {
  it('neutralizes spreadsheet formulas in exported values', () => {
    const csv = buildTeacherProgramCsv([
      {
        entry_uuid: '11111111-1111-4111-8111-111111111111',
        assignment_uuid: '22222222-2222-4222-8222-222222222222',
        meeting_index: 0,
        subject_uuid: '33333333-3333-4333-8333-333333333333',
        subject_code: '=FORMULA',
        subject_name: 'Mathematics',
        target_uuid: '44444444-4444-4444-8444-444444444444',
        target_name: 'Grade 7 A',
        room_uuid: '55555555-5555-4555-8555-555555555555',
        room_name: 'Room 1',
        time_slot_uuid: '66666666-6666-4666-8666-666666666666',
        day_of_week: 1,
        starts_at_minute: 420,
        ends_at_minute: 480,
      },
    ]);
    expect(csv).toContain("'=FORMULA");
    expect(csv).toContain('Monday');
  });
});
