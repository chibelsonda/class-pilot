export type AcademicCalendarDefaults = {
  schoolYearName: string;
  schoolYearStartsOn: string;
  schoolYearEndsOn: string;
  firstTermName: string;
  firstTermEndsOn: string;
  secondTermEndsOn: string | null;
  reviewedPolicyCode: string | null;
};

const DEPED_SY_2026_2027: AcademicCalendarDefaults = {
  schoolYearName: 'SY 2026–2027',
  schoolYearStartsOn: '2026-06-08',
  schoolYearEndsOn: '2027-04-08',
  firstTermName: 'Term 1',
  // DepEd fixes the outer school-year dates and term count. These intermediate
  // boundaries are school-confirmed setup values, not DepEd-issued national dates.
  firstTermEndsOn: '2026-09-25',
  secondTermEndsOn: '2027-01-08',
  reviewedPolicyCode: 'deped_do_009_2026_sy_2026_2027',
};

export function getAcademicCalendarDefaults(referenceDate = new Date()): AcademicCalendarDefaults {
  if (referenceDate.getFullYear() === 2026) {
    return { ...DEPED_SY_2026_2027 };
  }

  const year = referenceDate.getFullYear();
  return {
    schoolYearName: `SY ${year}–${year + 1}`,
    schoolYearStartsOn: `${year}-06-01`,
    schoolYearEndsOn: `${year + 1}-03-31`,
    firstTermName: 'Term 1',
    firstTermEndsOn: `${year}-09-30`,
    secondTermEndsOn: null,
    reviewedPolicyCode: null,
  };
}

export function getReviewedCalendarSetup(
  schoolYearName: string | null | undefined,
): AcademicCalendarDefaults | null {
  if (!schoolYearName || !/2026\D+2027/.test(schoolYearName)) return null;
  return { ...DEPED_SY_2026_2027 };
}
