import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import type { UUID } from '@/shared/schemas/identifiers';
import {
  clockTimeToMinute,
  personalAvailabilitySchema,
  teacherAbsenceSchema,
  teacherAccountLinkSchema,
  type PersonalAvailabilityValues,
  type TeacherAbsenceValues,
  type TeacherAccountLinkValues,
} from '../schemas/portal';
import {
  backendEffectiveDailyScheduleSchema,
  backendTeacherAbsenceMutationSchema,
  backendTeacherAbsenceSchema,
  backendTeacherAccountLinkOptionSchema,
  backendTeacherAccountLinkResponseSchema,
  backendTeacherPortalAvailabilityMutationSchema,
  backendTeacherPortalAvailabilitySchema,
  backendTeacherPortalContextSchema,
  backendTeacherPortalScheduleEntrySchema,
} from '../schemas/backendTeacherPortal';
import type {
  EffectiveDailyScheduleApiRow,
  TeacherAbsenceApiRow,
  TeacherAccountLinkOptionApiRow,
  TeacherPortalAvailabilityApiRow,
  TeacherPortalContextApiRow,
  TeacherPortalScheduleEntryApiRow,
} from '@/shared/types/database';

const list = <T>(itemSchema: z.ZodType<T>) =>
  z.object({
    success: z.literal(true),
    data: z.array(itemSchema),
  });
const contextResponseSchema = z.object({
  success: z.literal(true),
  data: backendTeacherPortalContextSchema.nullable(),
});
const mutationResponse = <T>(dataSchema: z.ZodType<T>) =>
  z.object({
    success: z.literal(true),
    data: dataSchema,
  });

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listTeacherAccountLinkOptions(
  schoolUuid: UUID,
  teacherUuid: UUID,
): Promise<TeacherAccountLinkOptionApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teacher-portal/account-links/${teacherUuid}`,
    list(backendTeacherAccountLinkOptionSchema),
  );
  return response.data;
}

export async function setTeacherAccountLink(
  schoolUuid: UUID,
  teacherUuid: UUID,
  rawValues: TeacherAccountLinkValues,
): Promise<void> {
  const values = teacherAccountLinkSchema.parse(rawValues);
  await requestApi(
    `/schools/${schoolUuid}/teacher-portal/account-links/${teacherUuid}`,
    mutationResponse(backendTeacherAccountLinkResponseSchema),
    { method: 'PUT', ...jsonRequest({ membership_uuid: values.membership_uuid || null }) },
  );
}

export async function getTeacherPortalContext(
  schoolUuid: UUID,
): Promise<TeacherPortalContextApiRow | null> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teacher-portal/context`,
    contextResponseSchema,
  );
  return response.data;
}

export async function listPublishedSchedule(
  schoolUuid: UUID,
  academicTermUuid: UUID,
): Promise<TeacherPortalScheduleEntryApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teacher-portal/schedule?academic_term_uuid=${academicTermUuid}`,
    list(backendTeacherPortalScheduleEntrySchema),
  );
  return response.data;
}

export async function listTeacherAvailability(
  schoolUuid: UUID,
  academicTermUuid: UUID,
): Promise<TeacherPortalAvailabilityApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teacher-portal/availability?academic_term_uuid=${academicTermUuid}`,
    list(backendTeacherPortalAvailabilitySchema),
  );
  return response.data;
}

export async function saveTeacherAvailability(
  schoolUuid: UUID,
  academicTermUuid: UUID,
  rawValues: PersonalAvailabilityValues,
  availabilityUuid?: UUID,
): Promise<void> {
  const values = personalAvailabilitySchema.parse(rawValues);
  await requestApi(
    `/schools/${schoolUuid}/teacher-portal/availability`,
    mutationResponse(backendTeacherPortalAvailabilityMutationSchema),
    {
      method: 'PUT',
      ...jsonRequest({
        academic_term_uuid: academicTermUuid,
        day_of_week: values.day_of_week,
        starts_at_minute: clockTimeToMinute(values.starts_at),
        ends_at_minute: clockTimeToMinute(values.ends_at),
        availability_type: values.availability_type,
        note: values.note,
        availability_uuid: availabilityUuid ?? null,
      }),
    },
  );
}

export async function archiveTeacherAvailability(
  schoolUuid: UUID,
  availabilityUuid: UUID,
): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/teacher-portal/availability/${availabilityUuid}`,
    mutationResponse(backendTeacherPortalAvailabilityMutationSchema),
    { method: 'DELETE' },
  );
}

export async function listTeacherAbsences(schoolUuid: UUID): Promise<TeacherAbsenceApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teacher-portal/absences`,
    list(backendTeacherAbsenceSchema),
  );
  return response.data;
}

export async function submitTeacherAbsence(
  schoolUuid: UUID,
  rawValues: TeacherAbsenceValues,
): Promise<void> {
  const values = teacherAbsenceSchema.parse(rawValues);
  await requestApi(
    `/schools/${schoolUuid}/teacher-portal/absences`,
    mutationResponse(backendTeacherAbsenceMutationSchema),
    { method: 'POST', ...jsonRequest(values) },
  );
}

export async function cancelTeacherAbsence(schoolUuid: UUID, absenceUuid: UUID): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/teacher-portal/absences/${absenceUuid}`,
    mutationResponse(backendTeacherAbsenceMutationSchema),
    { method: 'DELETE' },
  );
}

export async function listEffectiveDailySchedule(
  schoolUuid: UUID,
  occurrenceDate: string,
): Promise<EffectiveDailyScheduleApiRow[]> {
  const date = z.string().date().parse(occurrenceDate);
  const response = await requestApi(
    `/schools/${schoolUuid}/teacher-portal/daily-schedule?occurrence_date=${date}`,
    list(backendEffectiveDailyScheduleSchema),
  );
  return response.data;
}
