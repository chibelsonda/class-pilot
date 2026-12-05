import { describe, expect, it } from 'vitest';
import {
  DEFAULT_SUBJECT_COLOR,
  SUBJECT_COLOR_PALETTE,
  normalizeSubjectColor,
  selectUnusedSubjectColor,
} from '@/shared/academic-catalog/subjectColors';

describe('selectUnusedSubjectColor', () => {
  it('uses the default palette color when no subject colors exist', () => {
    expect(selectUnusedSubjectColor([])).toBe(DEFAULT_SUBJECT_COLOR);
  });

  it('skips used colors without depending on hex casing', () => {
    const usedColors = [DEFAULT_SUBJECT_COLOR.toLowerCase(), SUBJECT_COLOR_PALETTE[1]];

    expect(selectUnusedSubjectColor(usedColors)).toBe(SUBJECT_COLOR_PALETTE[2]);
  });

  it('generates an unused color after the curated palette is exhausted', () => {
    const selected = selectUnusedSubjectColor(SUBJECT_COLOR_PALETTE);
    const usedColors = new Set(SUBJECT_COLOR_PALETTE.map(normalizeSubjectColor));

    expect(selected).toMatch(/^#[0-9A-F]{6}$/);
    expect(usedColors.has(normalizeSubjectColor(selected))).toBe(false);
  });
});
