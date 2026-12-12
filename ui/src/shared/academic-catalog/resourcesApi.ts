import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendDepartmentSchema,
  backendDepartmentPageSchema,
  backendRoomSchema,
  backendRoomPageSchema,
  backendSectionSchema,
  backendSectionPageSchema,
  backendSubjectSchema,
  backendSubjectPageSchema,
  type BackendDepartmentPage,
  type BackendRoomPage,
  type BackendSectionPage,
  type BackendSubjectPage,
} from './backendResources';
import type { ResourceKind } from './resource';

interface PageInput {
  schoolUuid: string;
  search: string;
  page: number;
  pageSize: number;
}

function query(input: PageInput, schoolYearUuid?: string): string {
  const params = new URLSearchParams({
    page: String(input.page),
    page_size: String(input.pageSize),
  });
  if (input.search.trim()) params.set('search', input.search.trim());
  if (schoolYearUuid) params.set('school_year_uuid', schoolYearUuid);
  return params.toString();
}

export async function listDepartments(input: PageInput): Promise<BackendDepartmentPage> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/departments?${query(input)}`,
    backendDepartmentPageSchema,
  );
  return response.data;
}

export async function listSubjects(input: PageInput): Promise<BackendSubjectPage> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/subjects?${query(input)}`,
    backendSubjectPageSchema,
  );
  return response.data;
}

export async function listSections(
  input: PageInput & { schoolYearUuid: string },
): Promise<BackendSectionPage> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/sections?${query(input, input.schoolYearUuid)}`,
    backendSectionPageSchema,
  );
  return response.data;
}

export async function listRooms(input: PageInput): Promise<BackendRoomPage> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/rooms?${query(input)}`,
    backendRoomPageSchema,
  );
  return response.data;
}

const backendDepartmentResponseSchema = z.object({
  success: z.literal(true),
  data: backendDepartmentSchema,
});
const backendSubjectResponseSchema = z.object({
  success: z.literal(true),
  data: backendSubjectSchema,
});
const backendSectionResponseSchema = z.object({
  success: z.literal(true),
  data: backendSectionSchema,
});
const backendRoomResponseSchema = z.object({
  success: z.literal(true),
  data: backendRoomSchema,
});
const backendSuccessResponseSchema = z.object({ success: z.literal(true) });

function jsonRequest(body: object): RequestInit {
  return {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  };
}

export async function saveDepartment(input: {
  schoolUuid: string;
  resourceUuid: string | null;
  name: string;
  code: string;
}): Promise<z.infer<typeof backendDepartmentSchema>> {
  const method = input.resourceUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/departments${input.resourceUuid ? `/${input.resourceUuid}` : ''}`;
  const response = await requestApi(path, backendDepartmentResponseSchema, {
    ...jsonRequest({ name: input.name, code: input.code }),
    method,
  });
  return response.data;
}

export async function saveSubject(input: {
  schoolUuid: string;
  resourceUuid: string | null;
  departmentUuid: string | null;
  code: string;
  name: string;
  requiredRoomType: string | null;
  color: string;
}): Promise<z.infer<typeof backendSubjectSchema>> {
  const method = input.resourceUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/subjects${input.resourceUuid ? `/${input.resourceUuid}` : ''}`;
  const response = await requestApi(path, backendSubjectResponseSchema, {
    ...jsonRequest({
      department_uuid: input.departmentUuid,
      code: input.code,
      name: input.name,
      required_room_type: input.requiredRoomType,
      color: input.color,
    }),
    method,
  });
  return response.data;
}

export async function saveSection(input: {
  schoolUuid: string;
  resourceUuid: string | null;
  schoolYearUuid: string;
  code: string;
  name: string;
  gradeLevelUuid: string;
  studentCount: number;
}): Promise<z.infer<typeof backendSectionSchema>> {
  const method = input.resourceUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/sections${input.resourceUuid ? `/${input.resourceUuid}` : ''}`;
  const response = await requestApi(path, backendSectionResponseSchema, {
    ...jsonRequest({
      school_year_uuid: input.schoolYearUuid,
      code: input.code,
      name: input.name,
      grade_level_uuid: input.gradeLevelUuid,
      student_count: input.studentCount,
    }),
    method,
  });
  return response.data;
}

export async function saveRoom(input: {
  schoolUuid: string;
  resourceUuid: string | null;
  code: string;
  name: string;
  roomType: string;
  capacity: number;
}): Promise<z.infer<typeof backendRoomSchema>> {
  const method = input.resourceUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/rooms${input.resourceUuid ? `/${input.resourceUuid}` : ''}`;
  const response = await requestApi(path, backendRoomResponseSchema, {
    ...jsonRequest({
      code: input.code,
      name: input.name,
      room_type: input.roomType,
      capacity: input.capacity,
    }),
    method,
  });
  return response.data;
}

export async function archiveResource(
  kind: ResourceKind,
  schoolUuid: string,
  resourceUuid: string,
): Promise<void> {
  const response = await requestApi(
    `/schools/${schoolUuid}/${kind}/${resourceUuid}`,
    backendSuccessResponseSchema,
    { method: 'DELETE' },
  );
  if (!response.success) throw new Error('The backend did not confirm the archive operation.');
}
