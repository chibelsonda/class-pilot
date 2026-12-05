import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendTeacherSchema,
  backendTeacherPageSchema,
  type BackendTeacherPage,
} from '../schemas/backendTeacher';
import {
  backendTeacherSpecializationOptionsResponseSchema,
  backendTeacherSpecializationsSavedResponseSchema,
} from '../schemas/backendSpecializations';
import type { BackendTeacherSpecializationOption } from '../schemas/backendSpecializations';

export async function listTeachers(input: {
  schoolUuid: string;
  search?: string;
  page: number;
  pageSize: number;
}): Promise<BackendTeacherPage> {
  const params = new URLSearchParams({
    page: String(input.page),
    page_size: String(input.pageSize),
  });
  if (input.search?.trim()) params.set('search', input.search.trim());

  const response = await requestApi(
    `/schools/${input.schoolUuid}/teachers?${params.toString()}`,
    backendTeacherPageSchema,
  );
  return response.data;
}

const backendTeacherResponseSchema = z.object({
  success: z.literal(true),
  data: backendTeacherSchema,
});
const backendSuccessResponseSchema = z.object({ success: z.literal(true) });
const mediaResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({
    asset_uuid: z.string().uuid(),
    content_type: z.string(),
    size_bytes: z.number().int().positive(),
  }),
});

function mutationRequest(body?: object): RequestInit {
  return body
    ? {
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body),
      }
    : {};
}

export async function saveTeacher(input: {
  schoolUuid: string;
  teacherUuid: string | null;
  departmentUuid: string | null;
  employeeNumber: string | null;
  firstName: string;
  middleName: string | null;
  lastName: string;
  email: string | null;
}): Promise<z.infer<typeof backendTeacherSchema>> {
  const method = input.teacherUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/teachers${input.teacherUuid ? `/${input.teacherUuid}` : ''}`;
  const response = await requestApi(path, backendTeacherResponseSchema, {
    ...mutationRequest({
      department_uuid: input.departmentUuid,
      employee_number: input.employeeNumber,
      first_name: input.firstName,
      middle_name: input.middleName,
      last_name: input.lastName,
      email: input.email,
    }),
    method,
  });
  return response.data;
}

export async function archiveTeacher(schoolUuid: string, teacherUuid: string): Promise<void> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teachers/${teacherUuid}`,
    backendSuccessResponseSchema,
    { method: 'DELETE' },
  );
  if (!response.success) throw new Error('The backend did not confirm the archive operation.');
}

export async function listTeacherSpecializationOptions(
  schoolUuid: string,
  teacherUuid: string,
): Promise<BackendTeacherSpecializationOption[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teachers/${teacherUuid}/specializations`,
    backendTeacherSpecializationOptionsResponseSchema,
  );
  return response.data;
}

export async function saveTeacherSpecializationsToBackend(
  schoolUuid: string,
  teacherUuid: string,
  subjectUuids: string[],
): Promise<void> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teachers/${teacherUuid}/specializations`,
    backendTeacherSpecializationsSavedResponseSchema,
    {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ subject_uuids: subjectUuids }),
    },
  );
  if (!response.success) throw new Error('The backend did not confirm the specialization update.');
}

export async function uploadTeacherPhoto(
  schoolUuid: string,
  teacherUuid: string,
  file: File,
): Promise<string> {
  const form = new FormData();
  form.append('file', file);
  const response = await requestApi(
    `/schools/${schoolUuid}/media/teachers/${teacherUuid}/photo`,
    mediaResponseSchema,
    { method: 'POST', body: form },
  );
  return response.data.asset_uuid;
}

export async function removeTeacherPhoto(
  schoolUuid: string,
  teacherUuid: string,
): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/media/teachers/${teacherUuid}/photo`,
    backendSuccessResponseSchema,
    { method: 'DELETE' },
  );
}
