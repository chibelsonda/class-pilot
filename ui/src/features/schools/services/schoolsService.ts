import type { SchoolContextDto } from '../schemas/schoolContext';
import * as schoolsApi from './schoolsApi';

export type { SchoolContextDto } from '../schemas/schoolContext';

export interface OnboardSchoolInput {
  name: string;
  school_code?: string | undefined;
  school_year_name: string;
  school_year_starts_on: string;
  school_year_ends_on: string;
  term_name: string;
  term_ends_on: string;
}

export async function listAccessibleSchools(): Promise<SchoolContextDto[]> {
  return schoolsApi.listAccessibleSchools();
}

export function onboardSchool(input: OnboardSchoolInput): Promise<SchoolContextDto> {
  return schoolsApi.onboardSchool({
    name: input.name,
    schoolCode: input.school_code ?? '',
    schoolYearName: input.school_year_name,
    schoolYearStartsOn: input.school_year_starts_on,
    schoolYearEndsOn: input.school_year_ends_on,
    termName: input.term_name,
    termEndsOn: input.term_ends_on,
  });
}

export async function claimSchoolInvitation(claimCode: string): Promise<SchoolContextDto> {
  return schoolsApi.claimSchoolInvitation(claimCode);
}
