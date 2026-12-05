import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import { schoolProfileSchema, type SchoolProfileValues } from '../schemas/schoolProfile';
import { backendSchoolProfileSchema } from '../schemas/backendSchoolProfile';
import type { infer as ZodInfer } from 'zod';

export type SchoolProfileDto = ZodInfer<typeof backendSchoolProfileSchema>;

const profileResponseSchema = z.object({
  success: z.literal(true),
  data: backendSchoolProfileSchema,
});
const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({ school_uuid: z.string().uuid() }),
});
const mediaResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({
    asset_uuid: z.string().uuid(),
    content_type: z.string(),
    size_bytes: z.number().int().positive(),
  }),
});

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function getSchoolProfile(schoolUuid: string): Promise<SchoolProfileDto> {
  const response = await requestApi(`/schools/${schoolUuid}/profile`, profileResponseSchema);
  return response.data;
}

export async function saveSchoolProfile(
  schoolUuid: string,
  rawValues: SchoolProfileValues,
): Promise<void> {
  const values = schoolProfileSchema.parse(rawValues);
  await requestApi(`/schools/${schoolUuid}/profile`, mutationResponseSchema, {
    method: 'PUT',
    ...jsonRequest({
      name: values.name,
      school_code: values.school_code || null,
      school_type: values.school_type,
      region: values.region || null,
      schools_division: values.schools_division || null,
      district: values.district || null,
      address: values.address || null,
      school_head_name: values.school_head_name || null,
      contact_email: values.contact_email || null,
      contact_phone: values.contact_phone || null,
      supported_grade_levels: values.supported_grade_levels,
      timezone: values.timezone,
    }),
  });
}

export async function uploadSchoolLogo(schoolUuid: string, file: File): Promise<string> {
  const form = new FormData();
  form.append('file', file);
  const response = await requestApi(
    `/schools/${schoolUuid}/media/profile/logo`,
    mediaResponseSchema,
    { method: 'POST', body: form },
  );
  return response.data.asset_uuid;
}

export async function removeSchoolLogo(schoolUuid: string): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/media/profile/logo`,
    z.object({ success: z.literal(true) }),
    { method: 'DELETE' },
  );
}
