import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import { suggestBusinessCode } from '@/shared/lib/businessCode';
import type {
  CurriculumApiRow,
  CurriculumRequirementApiRow,
  GradeLevelApiRow,
  LearningGroupApiRow,
} from '@/shared/types/database';
import {
  configurationFormSchema,
  curriculumRequirementSchema,
  type ConfigurationKind,
  type CurriculumRequirementValues,
} from '../schemas/configuration';
import {
  backendCurriculumRequirementSchema,
  backendCurriculumSchema,
  backendGradeLevelSchema,
  backendLearningGroupSchema,
} from '../schemas/backendConfiguration';
import type { ConfigurationDto } from './configurationService';

export interface BackendConfigurationContext {
  schoolUuid: string;
  schoolYearUuid: string | null;
  academicTermUuid: string | null;
}

const gradeLevelsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendGradeLevelSchema),
});
const curriculaResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendCurriculumSchema),
});
const learningGroupsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendLearningGroupSchema),
});
const requirementsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendCurriculumRequirementSchema),
});
const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({ uuid: z.string().uuid() }),
});
const emptyResponseSchema = z.object({ success: z.literal(true) });

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listGradeLevels(schoolUuid: string): Promise<GradeLevelApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/grade-levels`,
    gradeLevelsResponseSchema,
  );
  return response.data;
}

export async function listConfigurations(
  kind: ConfigurationKind,
  context: BackendConfigurationContext,
): Promise<ConfigurationDto[]> {
  if (kind === 'grade-levels') {
    return listGradeLevels(context.schoolUuid);
  }
  if (kind === 'curricula') {
    const response = await requestApi(
      `/schools/${context.schoolUuid}/curricula`,
      curriculaResponseSchema,
    );
    return response.data satisfies CurriculumApiRow[];
  }
  if (!context.schoolYearUuid) throw new Error('Select an active school year first.');
  const termQuery = context.academicTermUuid
    ? `?academic_term_uuid=${encodeURIComponent(context.academicTermUuid)}`
    : '';
  const response = await requestApi(
    `/schools/${context.schoolUuid}/school-years/${context.schoolYearUuid}/learning-groups${termQuery}`,
    learningGroupsResponseSchema,
  );
  return response.data satisfies LearningGroupApiRow[];
}

export async function saveConfiguration(
  context: BackendConfigurationContext,
  editing: ConfigurationDto | null,
  rawValues: z.input<typeof configurationFormSchema>,
  newCurriculumVersion = false,
): Promise<void> {
  const values = configurationFormSchema.parse(rawValues);
  if (values.kind === 'grade-levels') {
    await requestApi(
      `/schools/${context.schoolUuid}/grade-levels`,
      z.object({ success: z.literal(true), data: backendGradeLevelSchema }),
      {
        method: 'PUT',
        ...jsonRequest({
          grade_level_uuid: isGradeLevel(editing) ? editing.uuid : null,
          grade_number: values.grade_number,
          label: values.label,
          stage: values.grade_number <= 10 ? 'junior_high' : 'senior_high',
        }),
      },
    );
    return;
  }
  if (values.kind === 'curricula') {
    await requestApi(
      `/schools/${context.schoolUuid}/curricula`,
      z.object({ success: z.literal(true), data: backendCurriculumSchema }),
      {
        method: 'PUT',
        ...jsonRequest({
          curriculum_uuid: isCurriculum(editing) ? editing.curriculum_uuid : null,
          version_uuid:
            isCurriculum(editing) && !newCurriculumVersion ? editing.version_uuid : null,
          name: values.name,
          description: values.description || null,
          version_label: values.version_label,
          effective_from: values.effective_from,
          effective_to: values.effective_to,
          verification_status: values.verification_status,
          policy_reference: values.policy_reference || null,
          version_is_active: values.version_is_active,
        }),
      },
    );
    return;
  }
  if (!context.schoolYearUuid) throw new Error('Select an active school year first.');
  await requestApi(
    `/schools/${context.schoolUuid}/school-years/${context.schoolYearUuid}/learning-groups`,
    mutationResponseSchema,
    {
      method: 'PUT',
      ...jsonRequest({
        learning_group_uuid: isLearningGroup(editing) ? editing.uuid : null,
        school_year_uuid: context.schoolYearUuid,
        academic_term_uuid: values.academic_term_uuid,
        name: values.name,
        code: values.code || suggestBusinessCode(values.name),
        group_type: values.group_type,
        section_uuids: values.section_uuids,
      }),
    },
  );
}

export async function archiveConfiguration(
  kind: ConfigurationKind,
  schoolUuid: string,
  item: ConfigurationDto,
): Promise<void> {
  const path =
    kind === 'grade-levels' && isGradeLevel(item)
      ? `/schools/${schoolUuid}/grade-levels/${item.uuid}`
      : kind === 'curricula' && isCurriculum(item)
        ? `/schools/${schoolUuid}/curricula/${item.curriculum_uuid}`
        : isLearningGroup(item)
          ? `/schools/${schoolUuid}/learning-groups/${item.uuid}`
          : null;
  if (!path) return;
  await requestApi(path, emptyResponseSchema, { method: 'DELETE' });
}

export async function listCurriculumRequirements(
  schoolUuid: string,
  versionUuid: string,
): Promise<CurriculumRequirementApiRow[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/curriculum-requirements?version_uuid=${encodeURIComponent(versionUuid)}`,
    requirementsResponseSchema,
  );
  return response.data;
}

export async function saveCurriculumRequirement(
  schoolUuid: string,
  versionUuid: string,
  requirementUuid: string | null,
  rawValues: CurriculumRequirementValues,
): Promise<void> {
  const values = curriculumRequirementSchema.parse(rawValues);
  await requestApi(`/schools/${schoolUuid}/curriculum-requirements`, mutationResponseSchema, {
    method: 'PUT',
    ...jsonRequest({
      requirement_uuid: requirementUuid,
      version_uuid: versionUuid,
      subject_uuid: values.subject_uuid,
      grade_level_uuid: values.grade_level_uuid,
      required_instructional_minutes: values.required_instructional_minutes,
      meetings_per_week: values.meetings_per_week,
      meeting_duration_minutes: values.meeting_duration_minutes,
      consecutive_periods: values.consecutive_periods,
      required_room_type: values.required_room_type || null,
    }),
  });
}

export async function archiveCurriculumRequirement(
  schoolUuid: string,
  requirementUuid: string,
): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/curriculum-requirements/${requirementUuid}`,
    emptyResponseSchema,
    { method: 'DELETE' },
  );
}

function isGradeLevel(item: ConfigurationDto | null): item is GradeLevelApiRow {
  return Boolean(item && 'grade_number' in item && 'stage' in item);
}

function isCurriculum(item: ConfigurationDto | null): item is CurriculumApiRow {
  return Boolean(item && 'curriculum_uuid' in item);
}

function isLearningGroup(item: ConfigurationDto | null): item is LearningGroupApiRow {
  return Boolean(item && 'group_type' in item && 'section_uuids' in item);
}
