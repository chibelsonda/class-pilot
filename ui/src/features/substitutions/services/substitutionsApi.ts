import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import type { UUID } from '@/shared/schemas/identifiers';
import type {
  ManagedTeacherAbsenceApiRow,
  PublishedEntryForDateApiRow,
  ScheduleExceptionApiRow,
  SubstituteRecommendationApiRow,
} from '@/shared/types/database';
import {
  absenceReviewSchema,
  exceptionReviewSchema,
  scheduleExceptionSchema,
  type AbsenceReviewValues,
  type ExceptionReviewValues,
  type ScheduleExceptionValues,
} from '../schemas/substitution';
import {
  backendAbsenceReviewSchema,
  backendManagedTeacherAbsenceSchema,
  backendPublishedEntryForDateSchema,
  backendScheduleExceptionReviewSchema,
  backendScheduleExceptionSchema,
  backendSubstituteRecommendationSchema,
  backendSubstitutionMutationSchema,
} from '../schemas/backendSubstitutions';

const list = <T>(itemSchema: z.ZodType<T>) =>
  z.object({
    success: z.literal(true),
    data: z.array(itemSchema),
  });
const mutation = <T>(dataSchema: z.ZodType<T>) =>
  z.object({
    success: z.literal(true),
    data: dataSchema,
  });

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listTeacherAbsencesForReview(
  schoolUuid: UUID,
): Promise<ManagedTeacherAbsenceApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/substitutions/absences`,
    list(backendManagedTeacherAbsenceSchema),
  );
  return response.data;
}

export async function reviewTeacherAbsence(
  schoolUuid: UUID,
  absenceUuid: UUID,
  rawValues: AbsenceReviewValues,
): Promise<void> {
  const values = absenceReviewSchema.parse(rawValues);
  await requestApi(
    `/schools/${schoolUuid}/substitutions/absences/${absenceUuid}/review`,
    mutation(backendAbsenceReviewSchema),
    { method: 'PUT', ...jsonRequest(values) },
  );
}

export async function listPublishedEntriesForDate(
  schoolUuid: UUID,
  occurrenceDate: string,
): Promise<PublishedEntryForDateApiRow[]> {
  const date = z.string().date().parse(occurrenceDate);
  const response = await requestApi(
    `/schools/${schoolUuid}/substitutions/entries?occurrence_date=${date}`,
    list(backendPublishedEntryForDateSchema),
  );
  return response.data;
}

export async function recommendSubstituteTeachers(
  schoolUuid: UUID,
  entryUuid: UUID,
  occurrenceDate: string,
): Promise<SubstituteRecommendationApiRow[]> {
  const date = z.string().date().parse(occurrenceDate);
  const response = await requestApi(
    `/schools/${schoolUuid}/substitutions/entries/${entryUuid}/recommendations?occurrence_date=${date}`,
    list(backendSubstituteRecommendationSchema),
  );
  return response.data;
}

export async function saveScheduleException(
  schoolUuid: UUID,
  rawValues: ScheduleExceptionValues,
): Promise<void> {
  const values = scheduleExceptionSchema.parse(rawValues);
  await requestApi(
    `/schools/${schoolUuid}/substitutions/exceptions`,
    mutation(backendSubstitutionMutationSchema),
    { method: 'POST', ...jsonRequest(values) },
  );
}

export async function listScheduleExceptions(schoolUuid: UUID): Promise<ScheduleExceptionApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/substitutions/exceptions`,
    list(backendScheduleExceptionSchema),
  );
  return response.data;
}

export async function reviewScheduleException(
  schoolUuid: UUID,
  exceptionUuid: UUID,
  rawValues: ExceptionReviewValues,
): Promise<void> {
  const values = exceptionReviewSchema.parse(rawValues);
  await requestApi(
    `/schools/${schoolUuid}/substitutions/exceptions/${exceptionUuid}/review`,
    mutation(backendScheduleExceptionReviewSchema),
    { method: 'PUT', ...jsonRequest(values) },
  );
}
