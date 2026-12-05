import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendAcademicTermSchema,
  backendDepedCalendarSetupSchema,
  backendSchoolYearSchema,
  type BackendAcademicTerm,
  type BackendSchoolYear,
} from '../schemas/backendPeriods';

const backendSchoolYearsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendSchoolYearSchema),
});
const backendAcademicTermsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendAcademicTermSchema),
});
const backendSchoolYearResponseSchema = z.object({
  success: z.literal(true),
  data: backendSchoolYearSchema,
});
const backendAcademicTermResponseSchema = z.object({
  success: z.literal(true),
  data: backendAcademicTermSchema,
});
const backendDepedCalendarSetupResponseSchema = z.object({
  success: z.literal(true),
  data: backendDepedCalendarSetupSchema,
});
const backendSuccessResponseSchema = z.object({ success: z.literal(true) });

function jsonRequest(body: object): RequestInit {
  return {
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  };
}

export async function listSchoolYears(schoolUuid: string): Promise<BackendSchoolYear[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/school-years`,
    backendSchoolYearsResponseSchema,
  );
  return response.data;
}

export async function listAcademicTerms(
  schoolUuid: string,
  schoolYearUuid: string,
): Promise<BackendAcademicTerm[]> {
  const params = new URLSearchParams({ school_year_uuid: schoolYearUuid });
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms?${params.toString()}`,
    backendAcademicTermsResponseSchema,
  );
  return response.data;
}

export async function saveSchoolYear(input: {
  schoolUuid: string;
  schoolYearUuid: string | null;
  name: string;
  startsOn: string;
  endsOn: string;
  isActive: boolean;
}): Promise<BackendSchoolYear> {
  const method = input.schoolYearUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/school-years${input.schoolYearUuid ? `/${input.schoolYearUuid}` : ''}`;
  const response = await requestApi(path, backendSchoolYearResponseSchema, {
    ...jsonRequest({
      name: input.name,
      starts_on: input.startsOn,
      ends_on: input.endsOn,
      is_active: input.isActive,
    }),
    method,
  });
  return response.data;
}

export async function saveAcademicTerm(input: {
  schoolUuid: string;
  schoolYearUuid: string;
  academicTermUuid: string | null;
  name: string;
  sequence: number;
  startsOn: string;
  endsOn: string;
  isActive: boolean;
}): Promise<BackendAcademicTerm> {
  const method = input.academicTermUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/academic-terms${input.academicTermUuid ? `/${input.academicTermUuid}` : ''}`;
  const response = await requestApi(path, backendAcademicTermResponseSchema, {
    ...jsonRequest({
      school_year_uuid: input.schoolYearUuid,
      name: input.name,
      sequence: input.sequence,
      starts_on: input.startsOn,
      ends_on: input.endsOn,
      is_active: input.isActive,
    }),
    method,
  });
  return response.data;
}

export async function archiveSchoolYear(schoolUuid: string, schoolYearUuid: string): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/school-years/${schoolYearUuid}`,
    backendSuccessResponseSchema,
    { method: 'DELETE' },
  );
}

export async function archiveAcademicTerm(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}`,
    backendSuccessResponseSchema,
    { method: 'DELETE' },
  );
}

export async function applyDepedCalendarSetup(input: {
  schoolUuid: string;
  schoolYearUuid: string;
  term1EndsOn: string;
  term2EndsOn: string;
}): Promise<z.infer<typeof backendDepedCalendarSetupSchema>> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/school-years/${input.schoolYearUuid}/deped-calendar`,
    backendDepedCalendarSetupResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({
        term_1_ends_on: input.term1EndsOn,
        term_2_ends_on: input.term2EndsOn,
      }),
    },
  );
  return response.data;
}
