import { describe, expect, it } from 'vitest';
import {
  DEFAULT_SUBJECT_COLOR,
  SUBJECT_COLOR_PALETTE,
} from '@/shared/academic-catalog/subjectColors';
import { fallbackSubjectColor, safeSubjectColor, subjectColorFor } from './subjectColor';

describe('subject timetable colors', () => {
  it('uses the saved subject color when it is valid', () => {
    expect(subjectColorFor('subject-a', new Map([['subject-a', '#1d4ed8']]))).toBe('#1D4ED8');
  });

  it('uses a stable palette fallback when no saved color is available', () => {
    const first = fallbackSubjectColor('subject-a');
    expect(first).toBe(fallbackSubjectColor('subject-a'));
    expect(SUBJECT_COLOR_PALETTE).toContain(first);
  });

  it('rejects malformed colors before exposing them to component styles', () => {
    expect(safeSubjectColor('not-a-color')).toBe(DEFAULT_SUBJECT_COLOR);
  });
});
