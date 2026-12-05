import type { UUID } from '@/shared/schemas/identifiers';
import type {
  EffectiveDailyScheduleApiRow,
  TeacherAbsenceApiRow,
  TeacherAccountLinkOptionApiRow,
  TeacherPortalAvailabilityApiRow,
  TeacherPortalContextApiRow,
  TeacherPortalScheduleEntryApiRow,
} from '@/shared/types/database';
import type {
  PersonalAvailabilityValues,
  TeacherAbsenceValues,
  TeacherAccountLinkValues,
} from '../schemas/portal';
import * as teacherPortalApi from './teacherPortalApi';

export async function listTeacherAccountLinkOptions(
  schoolUuid: UUID,
  teacherUuid: UUID,
): Promise<TeacherAccountLinkOptionApiRow[]> {
  return teacherPortalApi.listTeacherAccountLinkOptions(schoolUuid, teacherUuid);
}

export async function setTeacherAccountLink(
  schoolUuid: UUID,
  teacherUuid: UUID,
  rawValues: TeacherAccountLinkValues,
): Promise<void> {
  await teacherPortalApi.setTeacherAccountLink(schoolUuid, teacherUuid, rawValues);
}

export async function getTeacherPortalContext(
  schoolUuid: UUID,
): Promise<TeacherPortalContextApiRow | null> {
  return teacherPortalApi.getTeacherPortalContext(schoolUuid);
}

export async function listPublishedSchedule(
  schoolUuid: UUID,
  academicTermUuid: UUID,
): Promise<TeacherPortalScheduleEntryApiRow[]> {
  return teacherPortalApi.listPublishedSchedule(schoolUuid, academicTermUuid);
}

export async function listTeacherAvailability(
  schoolUuid: UUID,
  academicTermUuid: UUID,
): Promise<TeacherPortalAvailabilityApiRow[]> {
  return teacherPortalApi.listTeacherAvailability(schoolUuid, academicTermUuid);
}

export async function saveTeacherAvailability(
  schoolUuid: UUID,
  academicTermUuid: UUID,
  rawValues: PersonalAvailabilityValues,
  availabilityUuid?: UUID,
): Promise<void> {
  await teacherPortalApi.saveTeacherAvailability(
    schoolUuid,
    academicTermUuid,
    rawValues,
    availabilityUuid,
  );
}

export async function archiveTeacherAvailability(
  schoolUuid: UUID,
  availabilityUuid: UUID,
): Promise<void> {
  await teacherPortalApi.archiveTeacherAvailability(schoolUuid, availabilityUuid);
}

export async function listTeacherAbsences(schoolUuid: UUID): Promise<TeacherAbsenceApiRow[]> {
  return teacherPortalApi.listTeacherAbsences(schoolUuid);
}

export async function submitTeacherAbsence(
  schoolUuid: UUID,
  rawValues: TeacherAbsenceValues,
): Promise<void> {
  await teacherPortalApi.submitTeacherAbsence(schoolUuid, rawValues);
}

export async function cancelTeacherAbsence(schoolUuid: UUID, absenceUuid: UUID): Promise<void> {
  await teacherPortalApi.cancelTeacherAbsence(schoolUuid, absenceUuid);
}

export async function listEffectiveDailySchedule(
  schoolUuid: UUID,
  occurrenceDate: string,
): Promise<EffectiveDailyScheduleApiRow[]> {
  return teacherPortalApi.listEffectiveDailySchedule(schoolUuid, occurrenceDate);
}
