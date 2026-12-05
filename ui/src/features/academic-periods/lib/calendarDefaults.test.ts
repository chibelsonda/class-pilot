import { describe, expect, it } from 'vitest';
import { getAcademicCalendarDefaults, getReviewedCalendarSetup } from './calendarDefaults';

describe('getAcademicCalendarDefaults', () => {
  it('uses the reviewed DepEd SY 2026–2027 outer dates and three-term naming', () => {
    expect(getAcademicCalendarDefaults(new Date('2026-12-03T00:00:00+08:00'))).toEqual({
      schoolYearName: 'SY 2026–2027',
      schoolYearStartsOn: '2026-06-08',
      schoolYearEndsOn: '2027-04-08',
      firstTermName: 'Term 1',
      firstTermEndsOn: '2026-09-25',
      secondTermEndsOn: '2027-01-08',
      reviewedPolicyCode: 'deped_do_009_2026_sy_2026_2027',
    });
  });

  it('uses editable generic defaults when no reviewed annual calendar is bundled', () => {
    expect(getAcademicCalendarDefaults(new Date('2027-01-15T00:00:00+08:00'))).toEqual({
      schoolYearName: 'SY 2027–2028',
      schoolYearStartsOn: '2027-06-01',
      schoolYearEndsOn: '2028-03-31',
      firstTermName: 'Term 1',
      firstTermEndsOn: '2027-09-30',
      secondTermEndsOn: null,
      reviewedPolicyCode: null,
    });
  });

  it('returns the reviewed setup only for the covered school year', () => {
    expect(getReviewedCalendarSetup('SY 2026–2027')?.secondTermEndsOn).toBe('2027-01-08');
    expect(getReviewedCalendarSetup('SY 2027–2028')).toBeNull();
  });
});
