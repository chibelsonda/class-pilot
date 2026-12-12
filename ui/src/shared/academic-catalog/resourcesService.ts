import { suggestBusinessCode } from '@/shared/lib/businessCode';
import { DEFAULT_SUBJECT_COLOR } from './subjectColors';
import type {
  DepartmentApiRow,
  RoomApiRow,
  SectionApiRow,
  SubjectApiRow,
} from '@/shared/types/database';
import { resourceFormSchema, type ResourceFormValues, type ResourceKind } from './resource';
import * as resourcesApi from './resourcesApi';

export type ResourceDto = DepartmentApiRow | SubjectApiRow | SectionApiRow | RoomApiRow;

export interface ResourcePage {
  items: ResourceDto[];
  total: number;
}

export interface ResourceListInput {
  kind: ResourceKind;
  schoolUuid: string;
  schoolYearUuid: string | null;
  search: string;
  page: number;
  pageSize: number;
}

export interface CatalogPage<T> {
  items: T[];
  total: number;
}

export interface DepartmentSaveInput {
  schoolUuid: string;
  resourceUuid: string | null;
  name: string;
  code: string;
}

export interface SubjectSaveInput {
  schoolUuid: string;
  resourceUuid: string | null;
  departmentUuid: string | null;
  code: string;
  name: string;
  requiredRoomType: string | null;
  color: string;
}

export interface SectionSaveInput {
  schoolUuid: string;
  resourceUuid: string | null;
  schoolYearUuid: string;
  code: string;
  name: string;
  gradeLevelUuid: string;
  studentCount: number;
}

export interface RoomSaveInput {
  schoolUuid: string;
  resourceUuid: string | null;
  code: string;
  name: string;
  roomType: string;
  capacity: number;
}

export async function listResources(input: ResourceListInput): Promise<ResourcePage> {
  if (input.kind === 'departments') {
    return resourcesApi.listDepartments(input);
  }
  if (input.kind === 'subjects') {
    return resourcesApi.listSubjects(input);
  }
  if (input.kind === 'rooms') {
    return resourcesApi.listRooms(input);
  }
  if (!input.schoolYearUuid)
    throw new Error('Select an active school year before loading sections.');
  return resourcesApi.listSections({ ...input, schoolYearUuid: input.schoolYearUuid });
}

export async function listAllSubjects(schoolUuid: string): Promise<SubjectApiRow[]> {
  const pageSize = 100;
  const subjects: SubjectApiRow[] = [];
  let page = 1;
  let total = 0;

  do {
    const result = await listResources({
      kind: 'subjects',
      schoolUuid,
      schoolYearUuid: null,
      search: '',
      page,
      pageSize,
    });
    total = result.total;
    subjects.push(...result.items.filter(isSubject));
    if (result.items.length === 0) break;
    page += 1;
  } while (subjects.length < total);

  return subjects;
}

function narrowPage<T extends ResourceDto>(
  page: ResourcePage,
  guard: (resource: ResourceDto) => resource is T,
  entityName: string,
): CatalogPage<T> {
  const items = page.items.filter(guard);
  if (items.length !== page.items.length) {
    throw new Error(`The API returned an unexpected ${entityName} response.`);
  }
  return { items, total: page.total };
}

export async function listDepartments(
  input: Omit<ResourceListInput, 'kind'>,
): Promise<CatalogPage<DepartmentApiRow>> {
  return narrowPage(
    await listResources({ ...input, kind: 'departments' }),
    isDepartment,
    'department',
  );
}

export async function listSubjects(
  input: Omit<ResourceListInput, 'kind'>,
): Promise<CatalogPage<SubjectApiRow>> {
  return narrowPage(await listResources({ ...input, kind: 'subjects' }), isSubject, 'subject');
}

export async function listSections(
  input: Omit<ResourceListInput, 'kind'> & { schoolYearUuid: string },
): Promise<CatalogPage<SectionApiRow>> {
  return narrowPage(await listResources({ ...input, kind: 'sections' }), isSection, 'section');
}

export async function listRooms(
  input: Omit<ResourceListInput, 'kind'>,
): Promise<CatalogPage<RoomApiRow>> {
  return narrowPage(await listResources({ ...input, kind: 'rooms' }), isRoom, 'room');
}

export async function listAllSubjectColors(schoolUuid: string): Promise<string[]> {
  const subjects = await listAllSubjects(schoolUuid);
  return subjects.map((subject) => subject.color);
}

export async function saveResource(
  schoolUuid: string,
  schoolYearUuid: string | null,
  resourceUuid: string | null,
  rawValues: ResourceFormValues,
): Promise<ResourceDto> {
  const values = resourceFormSchema.parse(rawValues);
  const code = values.code || suggestBusinessCode(values.name);
  if (values.kind === 'departments') {
    return resourcesApi.saveDepartment({ schoolUuid, resourceUuid, name: values.name, code });
  }
  if (values.kind === 'subjects') {
    return resourcesApi.saveSubject({
      schoolUuid,
      resourceUuid,
      departmentUuid: values.department_uuid,
      code,
      name: values.name,
      requiredRoomType: values.required_room_type || null,
      color: values.color,
    });
  }
  if (values.kind === 'sections') {
    if (!schoolYearUuid) throw new Error('Select an active school year before saving a section.');
    if (!values.grade_level_uuid) throw new Error('Select a grade level.');
    return resourcesApi.saveSection({
      schoolUuid,
      resourceUuid,
      schoolYearUuid,
      code,
      name: values.name,
      gradeLevelUuid: values.grade_level_uuid,
      studentCount: values.student_count,
    });
  }
  return resourcesApi.saveRoom({
    schoolUuid,
    resourceUuid,
    code,
    name: values.name,
    roomType: values.room_type,
    capacity: values.capacity,
  });
}

export async function saveDepartment(input: DepartmentSaveInput): Promise<DepartmentApiRow> {
  const resource = await saveResource(input.schoolUuid, null, input.resourceUuid, {
    kind: 'departments',
    name: input.name,
    code: input.code,
    department_uuid: null,
    required_room_type: '',
    color: DEFAULT_SUBJECT_COLOR,
    grade_level_uuid: null,
    student_count: 0,
    room_type: '',
    capacity: 40,
  });
  if (!isDepartment(resource))
    throw new Error('The API returned an unexpected department response.');
  return resource;
}

export async function saveSubject(input: SubjectSaveInput): Promise<SubjectApiRow> {
  const resource = await saveResource(input.schoolUuid, null, input.resourceUuid, {
    kind: 'subjects',
    name: input.name,
    code: input.code,
    department_uuid: input.departmentUuid,
    required_room_type: input.requiredRoomType ?? '',
    color: input.color,
    grade_level_uuid: null,
    student_count: 0,
    room_type: '',
    capacity: 40,
  });
  if (!isSubject(resource)) throw new Error('The API returned an unexpected subject response.');
  return resource;
}

export async function saveSection(input: SectionSaveInput): Promise<SectionApiRow> {
  const resource = await saveResource(input.schoolUuid, input.schoolYearUuid, input.resourceUuid, {
    kind: 'sections',
    name: input.name,
    code: input.code,
    department_uuid: null,
    required_room_type: '',
    color: DEFAULT_SUBJECT_COLOR,
    grade_level_uuid: input.gradeLevelUuid,
    student_count: input.studentCount,
    room_type: '',
    capacity: 40,
  });
  if (!isSection(resource)) throw new Error('The API returned an unexpected section response.');
  return resource;
}

export async function saveRoom(input: RoomSaveInput): Promise<RoomApiRow> {
  const resource = await saveResource(input.schoolUuid, null, input.resourceUuid, {
    kind: 'rooms',
    name: input.name,
    code: input.code,
    department_uuid: null,
    required_room_type: '',
    color: DEFAULT_SUBJECT_COLOR,
    grade_level_uuid: null,
    student_count: 0,
    room_type: input.roomType,
    capacity: input.capacity,
  });
  if (!isRoom(resource)) throw new Error('The API returned an unexpected room response.');
  return resource;
}

export async function archiveResource(
  kind: ResourceKind,
  schoolUuid: string,
  resourceUuid: string,
): Promise<void> {
  await resourcesApi.archiveResource(kind, schoolUuid, resourceUuid);
}

export function isDepartment(resource: ResourceDto): resource is DepartmentApiRow {
  return !('color' in resource) && !('grade_level' in resource) && !('room_type' in resource);
}

export function isSubject(resource: ResourceDto): resource is SubjectApiRow {
  return 'color' in resource;
}

export function isSection(resource: ResourceDto): resource is SectionApiRow {
  return 'grade_level' in resource;
}

export function isRoom(resource: ResourceDto): resource is RoomApiRow {
  return 'room_type' in resource && 'capacity' in resource;
}

export async function archiveDepartment(schoolUuid: string, resourceUuid: string): Promise<void> {
  return resourcesApi.archiveResource('departments', schoolUuid, resourceUuid);
}

export async function archiveSubject(schoolUuid: string, resourceUuid: string): Promise<void> {
  return resourcesApi.archiveResource('subjects', schoolUuid, resourceUuid);
}

export async function archiveSection(schoolUuid: string, resourceUuid: string): Promise<void> {
  return resourcesApi.archiveResource('sections', schoolUuid, resourceUuid);
}

export async function archiveRoom(schoolUuid: string, resourceUuid: string): Promise<void> {
  return resourcesApi.archiveResource('rooms', schoolUuid, resourceUuid);
}
