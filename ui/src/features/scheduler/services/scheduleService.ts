import type { SchedulingProblem, SolverResult } from '@/engine/domain/types';
import type { ScheduleEntryApiRow, ScheduleVersionApiRow } from '@/shared/types/database';
import { generationSettingsSchema, type GenerationSettings } from '../schemas/generation';
import type { SavedBrowserSchedule } from '../schemas/backendSchedules';
import * as scheduleApi from './scheduleApi';

export function getSchedulingProblem(
  schoolUuid: string,
  academicTermUuid: string,
  rawSettings: GenerationSettings,
): Promise<SchedulingProblem> {
  const settings = generationSettingsSchema.parse(rawSettings);
  assertBrowserGenerationSettings(settings);
  return scheduleApi.getSchedulingProblem(
    schoolUuid,
    academicTermUuid,
    settings.seed,
    settings.time_limit_ms,
  );
}

export function saveGeneratedSchedule(
  problem: SchedulingProblem,
  result: SolverResult,
  settings: GenerationSettings,
  idempotencyKey = crypto.randomUUID(),
): Promise<SavedBrowserSchedule> {
  const parsedSettings = generationSettingsSchema.parse(settings);
  assertBrowserGenerationSettings(parsedSettings);
  if (result.entries.length === 0) {
    return Promise.reject(new Error('Cannot save a schedule without generated entries.'));
  }
  if (result.status !== 'feasible') {
    return Promise.reject(new Error('Only a complete feasible result can be saved.'));
  }
  return scheduleApi.saveGeneratedSchedule(
    problem.school_uuid,
    problem.academic_term_uuid,
    parsedSettings.seed,
    idempotencyKey,
    result.entries,
    problem.input_revision,
  );
}

function assertBrowserGenerationSettings(settings: GenerationSettings): void {
  if (
    settings.regeneration_scope !== 'full' ||
    settings.base_schedule_version_uuid !== null ||
    settings.scope_resource_uuid !== null
  ) {
    throw new Error(
      'Partial browser regeneration is not available yet. Use the advanced generation workflow.',
    );
  }
}

export async function listScheduleVersions(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<ScheduleVersionApiRow[]> {
  return scheduleApi.listScheduleVersions(schoolUuid, academicTermUuid);
}

export async function getScheduleEntries(
  schoolUuid: string,
  scheduleVersionUuid: string,
): Promise<ScheduleEntryApiRow[]> {
  return scheduleApi.getScheduleEntries(schoolUuid, scheduleVersionUuid);
}
