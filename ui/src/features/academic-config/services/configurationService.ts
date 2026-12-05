import type {
  CurriculumApiRow,
  CurriculumRequirementApiRow,
  GradeLevelApiRow,
  LearningGroupApiRow,
} from '@/shared/types/database';
import {
  configurationFormSchema,
  curriculumRequirementSchema,
  type ConfigurationFormValues,
  type ConfigurationKind,
  type CurriculumRequirementValues,
} from '../schemas/configuration';
import * as configurationApi from './configurationApi';

export type ConfigurationDto = GradeLevelApiRow | CurriculumApiRow | LearningGroupApiRow;

export interface ConfigurationContext {
  schoolUuid: string;
  schoolYearUuid: string | null;
  academicTermUuid: string | null;
}

export async function listConfigurations(
  kind: ConfigurationKind,
  context: ConfigurationContext,
): Promise<ConfigurationDto[]> {
  return configurationApi.listConfigurations(kind, context);
}

export async function saveConfiguration(
  context: ConfigurationContext,
  editing: ConfigurationDto | null,
  rawValues: ConfigurationFormValues,
  newCurriculumVersion = false,
): Promise<void> {
  const values = configurationFormSchema.parse(rawValues);
  await configurationApi.saveConfiguration(context, editing, values, newCurriculumVersion);
}

export async function archiveConfiguration(
  kind: ConfigurationKind,
  schoolUuid: string,
  item: ConfigurationDto,
): Promise<void> {
  await configurationApi.archiveConfiguration(kind, schoolUuid, item);
}

export async function listCurriculumRequirements(
  schoolUuid: string,
  versionUuid: string,
): Promise<CurriculumRequirementApiRow[]> {
  return configurationApi.listCurriculumRequirements(schoolUuid, versionUuid);
}

export async function saveCurriculumRequirement(
  schoolUuid: string,
  versionUuid: string,
  requirementUuid: string | null,
  rawValues: CurriculumRequirementValues,
): Promise<void> {
  const values = curriculumRequirementSchema.parse(rawValues);
  await configurationApi.saveCurriculumRequirement(
    schoolUuid,
    versionUuid,
    requirementUuid,
    values,
  );
}

export async function archiveCurriculumRequirement(
  schoolUuid: string,
  requirementUuid: string,
): Promise<void> {
  await configurationApi.archiveCurriculumRequirement(schoolUuid, requirementUuid);
}

export function isGradeLevel(item: ConfigurationDto | null): item is GradeLevelApiRow {
  return Boolean(item && 'grade_number' in item && 'stage' in item);
}

export function isCurriculum(item: ConfigurationDto | null): item is CurriculumApiRow {
  return Boolean(item && 'curriculum_uuid' in item);
}

export function isLearningGroup(item: ConfigurationDto | null): item is LearningGroupApiRow {
  return Boolean(item && 'group_type' in item && 'section_uuids' in item);
}
