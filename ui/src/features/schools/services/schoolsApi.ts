import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import { schoolContextListSchema, type SchoolContextDto } from '../schemas/schoolContext';

const listSchoolsResponseSchema = z.object({
  success: z.literal(true),
  data: schoolContextListSchema,
});

const claimInvitationResponseSchema = z.object({
  success: z.literal(true),
  data: schoolContextListSchema.element,
});

const onboardSchoolResponseSchema = z.object({
  success: z.literal(true),
  data: schoolContextListSchema.element,
});

function jsonRequest(body: object): RequestInit {
  return {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  };
}

export async function listAccessibleSchools(): Promise<SchoolContextDto[]> {
  const response = await requestApi('/schools', listSchoolsResponseSchema);
  return response.data;
}

export async function onboardSchool(input: {
  name: string;
  schoolCode: string;
  schoolYearName: string;
  schoolYearStartsOn: string;
  schoolYearEndsOn: string;
  termName: string;
  termEndsOn: string;
}): Promise<SchoolContextDto> {
  const response = await requestApi(
    '/schools/onboard',
    onboardSchoolResponseSchema,
    jsonRequest({
      name: input.name,
      school_code: input.schoolCode || null,
      school_year_name: input.schoolYearName,
      school_year_starts_on: input.schoolYearStartsOn,
      school_year_ends_on: input.schoolYearEndsOn,
      term_name: input.termName,
      term_ends_on: input.termEndsOn,
      timezone: 'Asia/Manila',
    }),
  );
  return response.data;
}

export async function claimSchoolInvitation(claimCode: string): Promise<SchoolContextDto> {
  const response = await requestApi('/invitations/claim', claimInvitationResponseSchema, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ claim_code: claimCode.trim() }),
  });
  return response.data;
}
