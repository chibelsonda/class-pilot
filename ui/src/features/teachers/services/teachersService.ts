import type { CreateTeacherInput } from '../schemas/teacher';
import type { UUID } from '@/shared/schemas/identifiers';
import type { TeacherSpecializationOptionApiRow } from '@/shared/types/database';
import { teacherSpecializationsSchema } from '../schemas/specializations';
import { listDepartments as listDepartmentsPage } from '@/features/departments/services/departmentsApi';
import * as teachersApi from './teachersApi';

export interface TeacherDto {
  uuid: UUID;
  school_uuid: UUID;
  department_uuid: UUID | null;
  employee_number: string | null;
  first_name: string;
  middle_name: string | null;
  last_name: string;
  email: string | null;
  photo_asset_uuid: string | null;
  photo_url: string | null;
  is_active: boolean;
}

export interface TeacherListResult {
  teachers: TeacherDto[];
  total: number;
}

export interface DepartmentDto {
  uuid: UUID;
  school_uuid: UUID;
  name: string;
  code: string | null;
  is_active: boolean;
}

export async function createTeacher(input: CreateTeacherInput): Promise<TeacherDto> {
  const teacher = await teachersApi.saveTeacher({
    schoolUuid: input.school_uuid,
    teacherUuid: null,
    departmentUuid: input.department_uuid,
    employeeNumber: input.employee_number || null,
    firstName: input.first_name,
    middleName: input.middle_name || null,
    lastName: input.last_name,
    email: input.email || null,
  });
  return { ...teacher, photo_url: null };
}

export async function updateTeacher(
  teacherUuid: UUID,
  input: CreateTeacherInput,
): Promise<TeacherDto> {
  const teacher = await teachersApi.saveTeacher({
    schoolUuid: input.school_uuid,
    teacherUuid,
    departmentUuid: input.department_uuid,
    employeeNumber: input.employee_number || null,
    firstName: input.first_name,
    middleName: input.middle_name || null,
    lastName: input.last_name,
    email: input.email || null,
  });
  return { ...teacher, photo_url: null };
}

export async function listTeachers(input: {
  school_uuid: UUID;
  search?: string;
  page: number;
  page_size: number;
}): Promise<TeacherListResult> {
  const result = await teachersApi.listTeachers({
    schoolUuid: input.school_uuid,
    ...(input.search !== undefined && { search: input.search }),
    page: input.page,
    pageSize: input.page_size,
  });
  return {
    teachers: result.items.map((teacher) => ({ ...teacher, photo_url: null })),
    total: result.total,
  };
}

export async function listAllTeachers(schoolUuid: UUID): Promise<TeacherDto[]> {
  const pageSize = 100;
  const teachers: TeacherDto[] = [];
  let page = 1;
  let total = 0;

  do {
    const result = await listTeachers({
      school_uuid: schoolUuid,
      page,
      page_size: pageSize,
    });
    teachers.push(...result.teachers);
    total = result.total;

    if (result.teachers.length === 0) break;
    page += 1;
  } while (teachers.length < total);

  return teachers;
}

export function uploadTeacherPhoto(
  schoolUuid: UUID,
  teacherUuid: UUID,
  file: File,
): Promise<string> {
  return teachersApi.uploadTeacherPhoto(schoolUuid, teacherUuid, file);
}

export function saveTeacherPhoto(
  schoolUuid: UUID,
  teacherUuid: UUID,
  photoPath: string | null,
): Promise<void> {
  void schoolUuid;
  void teacherUuid;
  void photoPath;
  return Promise.reject(new Error('Use uploadTeacherPhoto to replace a teacher photo.'));
}

export function removeTeacherPhoto(schoolUuid: UUID, teacherUuid: UUID): Promise<void> {
  return teachersApi.removeTeacherPhoto(schoolUuid, teacherUuid);
}

export async function archiveTeacher(schoolUuid: UUID, teacherUuid: UUID): Promise<void> {
  await teachersApi.archiveTeacher(schoolUuid, teacherUuid);
}

export async function listDepartments(schoolUuid: UUID): Promise<DepartmentDto[]> {
  const result = await listDepartmentsPage({
    schoolUuid,
    schoolYearUuid: null,
    search: '',
    page: 1,
    pageSize: 100,
  });
  return result.items;
}

export async function listTeacherSpecializationOptions(
  schoolUuid: UUID,
  teacherUuid: UUID,
): Promise<TeacherSpecializationOptionApiRow[]> {
  return teachersApi.listTeacherSpecializationOptions(schoolUuid, teacherUuid);
}

export async function saveTeacherSpecializations(
  schoolUuid: UUID,
  teacherUuid: UUID,
  subjectUuids: UUID[],
): Promise<void> {
  const values = teacherSpecializationsSchema.parse({ subject_uuids: subjectUuids });
  await teachersApi.saveTeacherSpecializationsToBackend(
    schoolUuid,
    teacherUuid,
    values.subject_uuids,
  );
}
