import { describe, expect, it } from 'vitest';
import { contains, isRangeCoveredByWindows, overlaps } from '../constraints/time';

describe('half-open time ranges', () => {
  it('does not treat adjacent ranges as overlapping', () => {
    expect(
      overlaps({ start_minute: 450, end_minute: 510 }, { start_minute: 510, end_minute: 570 }),
    ).toBe(false);
  });

  it('detects a real overlap', () => {
    expect(
      overlaps({ start_minute: 450, end_minute: 520 }, { start_minute: 510, end_minute: 570 }),
    ).toBe(true);
  });

  it('detects containment', () => {
    expect(
      contains({ start_minute: 420, end_minute: 720 }, { start_minute: 450, end_minute: 510 }),
    ).toBe(true);
  });

  it('treats adjacent availability windows as continuous coverage', () => {
    expect(
      isRangeCoveredByWindows(1, { start_minute: 450, end_minute: 570 }, [
        { day: 1, start_minute: 450, end_minute: 510 },
        { day: 1, start_minute: 510, end_minute: 570 },
      ]),
    ).toBe(true);
  });

  it('rejects availability coverage with a gap', () => {
    expect(
      isRangeCoveredByWindows(1, { start_minute: 450, end_minute: 580 }, [
        { day: 1, start_minute: 450, end_minute: 510 },
        { day: 1, start_minute: 520, end_minute: 580 },
      ]),
    ).toBe(false);
  });
});
