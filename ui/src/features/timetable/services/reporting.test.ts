import { describe, expect, it } from 'vitest';
import type { ScheduleEntryApiRow } from '@/shared/types/database';
import {
  buildPrintableScheduleHtml,
  buildScheduleCsv,
  buildScheduleExcelXml,
  compareScheduleEntries,
} from './reporting';

const entry: ScheduleEntryApiRow = {
  entry_uuid: '11111111-1111-4111-8111-111111111111',
  assignment_uuid: '22222222-2222-4222-8222-222222222222',
  meeting_index: 1,
  teacher_uuid: '33333333-3333-4333-8333-333333333333',
  teacher_name: 'Juan Dela Cruz',
  subject_uuid: '44444444-4444-4444-8444-444444444444',
  subject_code: 'MATH7',
  subject_name: 'Mathematics, Grade 7',
  target_uuid: '55555555-5555-4555-8555-555555555555',
  target_name: 'Rizal',
  room_uuid: '66666666-6666-4666-8666-666666666666',
  room_name: 'Room 101',
  time_slot_uuid: '77777777-7777-4777-8777-777777777777',
  day_of_week: 1,
  starts_at_minute: 420,
  ends_at_minute: 480,
  is_locked: false,
};

const context = {
  schoolName: 'Testing & Learning',
  schoolCode: '301234',
  schoolYearName: 'SY 2026–2027',
  termName: 'First Term',
  versionLabel: 'Version 2',
  versionStatus: 'under_review',
  revision: 3,
  viewLabel: 'Teacher',
  resourceName: 'Juan Dela Cruz',
  resourceDetail: 'Employee T-001',
  generatedAt: 'Dec 2, 2026, 4:30 PM',
};

describe('schedule reporting', () => {
  it('builds escaped CSV, Excel XML, and printable HTML', () => {
    expect(buildScheduleCsv([entry])).toContain('"Mathematics, Grade 7"');
    const excel = buildScheduleExcelXml([entry], context);
    const parsed = new DOMParser().parseFromString(excel, 'application/xml');

    expect(parsed.querySelector('parsererror')).toBeNull();
    expect(excel).toContain('Testing &amp; Learning · School ID 301234');
    expect(excel).toContain('SY 2026–2027');
    expect(excel).toContain('Version 2 · Revision 3');
    expect(excel).toContain('Teacher schedule · Juan Dela Cruz');
    expect(excel).toContain('ss:Name="Weekly Schedule"');
    expect(excel).toContain('ss:Name="Meeting Details"');
    expect(excel).toContain('Weekly minutes');
    expect(excel).toContain('ss:Type="Number">60</Data>');
    expect(excel).toContain('7:00 AM–8:00 AM');
    expect(excel).toContain('4:00 PM–5:00 PM');
    expect(excel.match(/ss:StyleID="TimeCell"/g)).toHaveLength(10);
    expect(excel).not.toContain(entry.entry_uuid);
    expect(buildPrintableScheduleHtml([entry], context)).toContain('<td>Monday</td>');
  });

  it('neutralizes spreadsheet formulas in exported labels', () => {
    expect(buildScheduleCsv([{ ...entry, subject_name: '=1+1' }])).toContain("'=1+1");
  });

  it('classifies version differences by stable assignment meeting identity', () => {
    const changed = { ...entry, room_uuid: '88888888-8888-4888-8888-888888888888' };
    const result = compareScheduleEntries([entry], [changed]);
    expect(result).toMatchObject({ added: 0, removed: 0, changed: 1, unchanged: 0 });
    expect(result.rows[0]?.status).toBe('changed');
  });
});
