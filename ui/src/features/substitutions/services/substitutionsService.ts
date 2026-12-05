import type { UUID } from '@/shared/schemas/identifiers';
import type {
  ManagedTeacherAbsenceApiRow,
  PublishedEntryForDateApiRow,
  ScheduleExceptionApiRow,
  SubstituteRecommendationApiRow,
} from '@/shared/types/database';
import type {
  AbsenceReviewValues,
  ExceptionReviewValues,
  ScheduleExceptionValues,
} from '../schemas/substitution';
import * as substitutionsApi from './substitutionsApi';

export async function listTeacherAbsencesForReview(
  schoolUuid: UUID,
): Promise<ManagedTeacherAbsenceApiRow[]> {
  return substitutionsApi.listTeacherAbsencesForReview(schoolUuid);
}

export async function reviewTeacherAbsence(
  schoolUuid: UUID,
  absenceUuid: UUID,
  rawValues: AbsenceReviewValues,
): Promise<void> {
  await substitutionsApi.reviewTeacherAbsence(schoolUuid, absenceUuid, rawValues);
}

export async function listPublishedEntriesForDate(
  schoolUuid: UUID,
  occurrenceDate: string,
): Promise<PublishedEntryForDateApiRow[]> {
  return substitutionsApi.listPublishedEntriesForDate(schoolUuid, occurrenceDate);
}

export async function recommendSubstituteTeachers(
  schoolUuid: UUID,
  entryUuid: UUID,
  occurrenceDate: string,
): Promise<SubstituteRecommendationApiRow[]> {
  return substitutionsApi.recommendSubstituteTeachers(schoolUuid, entryUuid, occurrenceDate);
}

export async function saveScheduleException(
  schoolUuid: UUID,
  rawValues: ScheduleExceptionValues,
): Promise<void> {
  await substitutionsApi.saveScheduleException(schoolUuid, rawValues);
}

export async function listScheduleExceptions(schoolUuid: UUID): Promise<ScheduleExceptionApiRow[]> {
  return substitutionsApi.listScheduleExceptions(schoolUuid);
}

export async function reviewScheduleException(
  schoolUuid: UUID,
  exceptionUuid: UUID,
  rawValues: ExceptionReviewValues,
): Promise<void> {
  await substitutionsApi.reviewScheduleException(schoolUuid, exceptionUuid, rawValues);
}
