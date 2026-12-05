import type { AcademicTermApiRow, SchoolYearApiRow } from '@/shared/types/database';
import { periodFormSchema, type PeriodFormValues, type PeriodKind } from '../schemas/period';
import * as periodsApi from './periodsApi';

export type PeriodDto = SchoolYearApiRow | AcademicTermApiRow;

export type DepedCalendarSetupResult = {
  school_year_uuid: string;
  school_year_starts_on: string;
  school_year_ends_on: string;
  academic_term_count: number;
};

export async function listPeriods(
  kind: PeriodKind,
  schoolUuid: string,
  schoolYearUuid: string | null,
): Promise<PeriodDto[]> {
  if (kind === 'school-years') {
    return periodsApi.listSchoolYears(schoolUuid);
  }
  if (!schoolYearUuid) throw new Error('Select an active school year before managing terms.');
  return periodsApi.listAcademicTerms(schoolUuid, schoolYearUuid);
}

export async function savePeriod(
  schoolUuid: string,
  schoolYearUuid: string | null,
  periodUuid: string | null,
  rawValues: PeriodFormValues,
): Promise<PeriodDto> {
  const values = periodFormSchema.parse(rawValues);
  if (values.kind === 'school-years') {
    return periodsApi.saveSchoolYear({
      schoolUuid,
      schoolYearUuid: periodUuid,
      name: values.name,
      startsOn: values.starts_on,
      endsOn: values.ends_on,
      isActive: values.is_active,
    });
  }
  if (!schoolYearUuid) throw new Error('Select an active school year before saving a term.');
  return periodsApi.saveAcademicTerm({
    schoolUuid,
    schoolYearUuid,
    academicTermUuid: periodUuid,
    name: values.name,
    sequence: values.sequence,
    startsOn: values.starts_on,
    endsOn: values.ends_on,
    isActive: values.is_active,
  });
}

export async function archivePeriod(
  kind: PeriodKind,
  schoolUuid: string,
  periodUuid: string,
): Promise<void> {
  if (kind === 'school-years') {
    await periodsApi.archiveSchoolYear(schoolUuid, periodUuid);
    return;
  }
  await periodsApi.archiveAcademicTerm(schoolUuid, periodUuid);
}

export async function applyDepedCalendarSetup(
  schoolUuid: string,
  schoolYearUuid: string,
  term1EndsOn: string,
  term2EndsOn: string,
): Promise<DepedCalendarSetupResult> {
  return periodsApi.applyDepedCalendarSetup({
    schoolUuid,
    schoolYearUuid,
    term1EndsOn,
    term2EndsOn,
  });
}

export function isAcademicTerm(period: PeriodDto): period is AcademicTermApiRow {
  return 'sequence' in period;
}
