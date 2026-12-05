import { listRooms } from '@/features/rooms/services/roomsApi';
import { listSections } from '@/features/sections/services/sectionsApi';
import { listTeachers } from '@/features/teachers/services/teachersService';
import type { ScheduleViewKind } from '../lib/scheduleViews';

const PAGE_SIZE = 100;

export interface ScheduleViewOption {
  uuid: string;
  label: string;
  detail: string;
}

async function listTeacherOptions(schoolUuid: string): Promise<ScheduleViewOption[]> {
  const options: ScheduleViewOption[] = [];
  let page = 1;
  let total = 0;

  do {
    const result = await listTeachers({
      school_uuid: schoolUuid,
      search: '',
      page,
      page_size: PAGE_SIZE,
    });
    total = result.total;
    options.push(
      ...result.teachers
        .filter((teacher) => teacher.is_active)
        .map((teacher) => ({
          uuid: teacher.uuid,
          label: [teacher.first_name, teacher.middle_name, teacher.last_name]
            .filter(Boolean)
            .join(' '),
          detail: teacher.employee_number
            ? `Employee ${teacher.employee_number}`
            : 'Active teacher',
        })),
    );
    if (result.teachers.length === 0) break;
    page += 1;
  } while ((page - 1) * PAGE_SIZE < total);

  return options.sort((left, right) => left.label.localeCompare(right.label));
}

async function listResourceOptions(
  kind: Extract<ScheduleViewKind, 'section' | 'room'>,
  schoolUuid: string,
  schoolYearUuid: string | null,
): Promise<ScheduleViewOption[]> {
  const options: ScheduleViewOption[] = [];
  let page = 1;
  let total = 0;

  do {
    if (kind === 'section' && !schoolYearUuid) {
      throw new Error('Select an active school year before loading sections.');
    }
    const activeSchoolYearUuid = schoolYearUuid;
    const result =
      kind === 'section'
        ? await listSections({
            schoolUuid,
            schoolYearUuid: activeSchoolYearUuid,
            search: '',
            page,
            pageSize: PAGE_SIZE,
          })
        : await listRooms({
            schoolUuid,
            schoolYearUuid,
            search: '',
            page,
            pageSize: PAGE_SIZE,
          });
    total = result.total;
    for (const resource of result.items) {
      if (kind === 'section' && resource.is_active) {
        options.push({
          uuid: resource.uuid,
          label: resource.name,
          detail: `${resource.code} · Grade ${resource.grade_level}`,
        });
      }
      if (kind === 'room' && resource.is_active) {
        options.push({
          uuid: resource.uuid,
          label: resource.name,
          detail: `${resource.code} · ${resource.room_type} · ${resource.capacity} seats`,
        });
      }
    }
    if (result.items.length === 0) break;
    page += 1;
  } while ((page - 1) * PAGE_SIZE < total);

  return options.sort((left, right) => left.label.localeCompare(right.label));
}

export async function listScheduleViewOptions(
  kind: ScheduleViewKind,
  schoolUuid: string,
  schoolYearUuid: string | null,
): Promise<ScheduleViewOption[]> {
  if (kind === 'teacher') return listTeacherOptions(schoolUuid);
  return listResourceOptions(kind, schoolUuid, schoolYearUuid);
}
