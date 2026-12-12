<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { Archive, BookOpenCheck, CircleAlert, Layers3, Pencil, Plus } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { suggestBusinessCode } from '@/shared/lib/businessCode';
import { SUPPORTED_MEETING_DURATIONS } from '@/shared/lib/schedulingDurations';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useToast } from '@/shared/composables/useToast';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { useContextStore } from '@/features/settings/stores/context';
import { listSections } from '@/features/sections/services/sectionsApi';
import { listSubjects } from '@/features/subjects/services/subjectsApi';
import type { CurriculumRequirementApiRow, SectionApiRow } from '@/shared/types/database';
import {
  configurationFormSchema,
  curriculumRequirementSchema,
  type ConfigurationFormValues,
  type ConfigurationKind,
  type CurriculumRequirementValues,
} from '../schemas/configuration';
import {
  archiveConfiguration,
  archiveCurriculumRequirement,
  isCurriculum,
  isGradeLevel,
  isLearningGroup,
  listConfigurations,
  listCurriculumRequirements,
  saveConfiguration,
  saveCurriculumRequirement,
  type ConfigurationDto,
} from '../services/configurationService';
import { listGradeLevels } from '../services/configurationApi';

const props = defineProps<{ kind: ConfigurationKind }>();
const context = useContextStore();
const queryClient = useQueryClient();
const drawerOpen = ref(false);
const requirementDrawerOpen = ref(false);
const editing = ref<ConfigurationDto | null>(null);
const codeWasEdited = ref(false);
const editingRequirement = ref<CurriculumRequirementApiRow | null>(null);
const selectedCurriculum = ref<ConfigurationDto | null>(null);
const createNewVersion = ref(false);
const submissionError = ref<string | null>(null);
const requirementError = ref<string | null>(null);
const toast = useToast();
const { requestConfirmation } = useConfirmationDialog();
const schoolUuid = computed(() => context.activeSchoolUuid);
const schoolYearUuid = computed(() => context.activeSchoolYearUuid);
const academicTermUuid = computed(() => context.activeTermUuid);
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canManage = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);

const copy = computed(() => {
  const definitions = {
    'grade-levels': {
      title: 'Grade levels',
      singular: 'grade level',
      description: 'Define the Grade 7–12 levels available for curriculum and scheduling rules.',
    },
    curricula: {
      title: 'Curricula',
      singular: 'curriculum',
      description:
        'Maintain versioned, school-specific curriculum configurations and instructional requirements.',
    },
    'learning-groups': {
      title: 'Learning groups',
      singular: 'learning group',
      description: 'Combine sections for electives, subgroups, and cross-section instruction.',
    },
  } as const;
  return definitions[props.kind];
});
const configurationColumns = computed(() => [
  { key: 'name', label: 'Name' },
  { key: 'details', label: 'Details' },
  ...(props.kind === 'curricula' ? [{ key: 'status', label: 'Status' }] : []),
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);
const requirementColumns = computed(() => [
  { key: 'subject', label: 'Subject' },
  { key: 'grade', label: 'Grade' },
  { key: 'minutes', label: 'Weekly requirement' },
  { key: 'room', label: 'Room type' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);

const configurationContext = computed(() => ({
  schoolUuid: schoolUuid.value ?? '',
  schoolYearUuid: schoolYearUuid.value,
  academicTermUuid: academicTermUuid.value,
}));

const configurationsQuery = useQuery({
  queryKey: computed(() => [
    'academic-configurations',
    props.kind,
    schoolUuid.value,
    schoolYearUuid.value,
    academicTermUuid.value,
  ]),
  queryFn: () => listConfigurations(props.kind, configurationContext.value),
  enabled: computed(() =>
    Boolean(schoolUuid.value && (props.kind !== 'learning-groups' || schoolYearUuid.value)),
  ),
});

const gradeLevelsQuery = useQuery({
  queryKey: computed(() => ['grade-levels', schoolUuid.value]),
  queryFn: () => listGradeLevels(configurationContext.value.schoolUuid),
  enabled: computed(() => Boolean(schoolUuid.value && props.kind === 'curricula')),
});
const availableGradeNumbers = computed(() =>
  [7, 8, 9, 10, 11, 12].filter(
    (number) =>
      !configurationsQuery.data.value?.some(
        (item) => isGradeLevel(item) && item.is_active && item.grade_number === number,
      ),
  ),
);
const gradeNumberOptions = computed(() =>
  isGradeLevel(editing.value) ? [editing.value.grade_number] : availableGradeNumbers.value,
);

const sectionsQuery = useQuery({
  queryKey: computed(() => [
    'configuration-section-options',
    schoolUuid.value,
    schoolYearUuid.value,
  ]),
  queryFn: () =>
    listSections({
      schoolUuid: schoolUuid.value ?? '',
      schoolYearUuid: schoolYearUuid.value ?? '',
      search: '',
      page: 1,
      pageSize: 100,
    }),
  enabled: computed(() => Boolean(drawerOpen.value && props.kind === 'learning-groups')),
});

const subjectsQuery = useQuery({
  queryKey: computed(() => ['configuration-subject-options', schoolUuid.value]),
  queryFn: () =>
    listSubjects({
      schoolUuid: schoolUuid.value ?? '',
      schoolYearUuid: schoolYearUuid.value,
      search: '',
      page: 1,
      pageSize: 100,
    }),
  enabled: computed(() => Boolean(requirementDrawerOpen.value && schoolUuid.value)),
});

const requirementsQuery = useQuery({
  queryKey: computed(() => [
    'curriculum-requirements',
    schoolUuid.value,
    isCurriculum(selectedCurriculum.value) ? selectedCurriculum.value.version_uuid : null,
  ]),
  queryFn: () => {
    if (!schoolUuid.value || !isCurriculum(selectedCurriculum.value)) return [];
    return listCurriculumRequirements(schoolUuid.value, selectedCurriculum.value.version_uuid);
  },
  enabled: computed(() => Boolean(schoolUuid.value && isCurriculum(selectedCurriculum.value))),
});

function configurationDefaults(): ConfigurationFormValues {
  return {
    kind: props.kind,
    grade_number: 7,
    label: 'Grade 7',
    name: '',
    description: '',
    version_label: 'Version 1',
    effective_from: null,
    effective_to: null,
    verification_status: 'unverified',
    policy_reference: '',
    version_is_active: true,
    code: '',
    group_type: 'cross_section',
    academic_term_uuid: academicTermUuid.value,
    section_uuids: [],
  };
}

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(configurationFormSchema),
  initialValues: configurationDefaults(),
});
const [gradeNumber] = defineField('grade_number');
const [label] = defineField('label');
const [name] = defineField('name');
const [description] = defineField('description');
const [versionLabel] = defineField('version_label');
const [effectiveFrom] = defineField('effective_from');
const [effectiveTo] = defineField('effective_to');
const [verificationStatus] = defineField('verification_status');
const [policyReference] = defineField('policy_reference');
const [versionIsActive] = defineField('version_is_active');
const [code] = defineField('code');
const [groupType] = defineField('group_type');
const [academicTerm] = defineField('academic_term_uuid');
const [sectionUuids] = defineField('section_uuids');

function requirementDefaults(): CurriculumRequirementValues {
  return {
    subject_uuid: '',
    grade_level_uuid: '',
    required_instructional_minutes: 225,
    meetings_per_week: 5,
    meeting_duration_minutes: 45,
    consecutive_periods: 1,
    required_room_type: '',
  };
}

const requirementForm = useForm({
  validationSchema: toTypedSchema(curriculumRequirementSchema),
  initialValues: requirementDefaults(),
});
const [subjectUuid] = requirementForm.defineField('subject_uuid');
const [gradeLevelUuid] = requirementForm.defineField('grade_level_uuid');
const [requiredMinutes] = requirementForm.defineField('required_instructional_minutes');
const [meetingsPerWeek] = requirementForm.defineField('meetings_per_week');
const [meetingDuration] = requirementForm.defineField('meeting_duration_minutes');
const [consecutivePeriods] = requirementForm.defineField('consecutive_periods');
const [requiredRoomType] = requirementForm.defineField('required_room_type');

function openCreate(): void {
  editing.value = null;
  codeWasEdited.value = false;
  createNewVersion.value = false;
  submissionError.value = null;
  const values = configurationDefaults();
  if (props.kind === 'grade-levels') {
    const grade = availableGradeNumbers.value[0];
    if (grade === undefined) return;
    values.grade_number = grade;
    values.label = `Grade ${grade}`;
  }
  resetForm({ values });
  drawerOpen.value = true;
}

function editValues(item: ConfigurationDto): ConfigurationFormValues {
  const values = configurationDefaults();
  if (isGradeLevel(item)) {
    values.grade_number = item.grade_number;
    values.label = item.label;
  } else if (isCurriculum(item)) {
    values.name = item.name;
    values.description = item.description ?? '';
    values.version_label = item.version_label;
    values.effective_from = item.effective_from;
    values.effective_to = item.effective_to;
    values.verification_status =
      item.verification_status === 'verified' ? 'pending_review' : item.verification_status;
    values.policy_reference = item.policy_reference ?? '';
    values.version_is_active = item.version_is_active;
  } else if (isLearningGroup(item)) {
    values.name = item.name;
    values.code = item.code;
    values.group_type = item.group_type;
    values.academic_term_uuid = item.academic_term_uuid;
    values.section_uuids = item.section_uuids;
  }
  return values;
}

function openEdit(item: ConfigurationDto): void {
  editing.value = item;
  codeWasEdited.value = true;
  createNewVersion.value = false;
  submissionError.value = null;
  resetForm({ values: editValues(item) });
  drawerOpen.value = true;
}

function openNewVersion(item: ConfigurationDto): void {
  if (!isCurriculum(item)) return;
  editing.value = item;
  createNewVersion.value = true;
  submissionError.value = null;
  const values = editValues(item);
  values.version_label = '';
  values.verification_status = 'unverified';
  values.version_is_active = true;
  resetForm({ values });
  drawerOpen.value = true;
}

watch(name, (value) => {
  if (props.kind === 'learning-groups' && !editing.value && !codeWasEdited.value) {
    code.value = suggestBusinessCode(value ?? '');
  }
});

function closeDrawer(): void {
  drawerOpen.value = false;
  editing.value = null;
  createNewVersion.value = false;
  submissionError.value = null;
}

const submitConfiguration = handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  submissionError.value = null;
  try {
    await saveConfiguration(
      configurationContext.value,
      editing.value,
      values,
      createNewVersion.value,
    );
    toast.success(`${copy.value.singular[0]?.toUpperCase()}${copy.value.singular.slice(1)} saved.`);
    closeDrawer();
    await queryClient.invalidateQueries({ queryKey: ['academic-configurations'] });
    if (props.kind === 'grade-levels') {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['grade-levels', schoolUuid.value] }),
        queryClient.invalidateQueries({ queryKey: ['school-profile', schoolUuid.value] }),
      ]);
    }
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The record could not be saved.';
  }
});

const archiveMutation = useMutation({
  mutationFn: async (item: ConfigurationDto) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await archiveConfiguration(props.kind, schoolUuid.value, item);
    return item;
  },
  onSuccess: async () => {
    toast.success(
      `${copy.value.singular[0]?.toUpperCase()}${copy.value.singular.slice(1)} archived.`,
    );
    selectedCurriculum.value = null;
    await queryClient.invalidateQueries({ queryKey: ['academic-configurations'] });
    if (props.kind === 'grade-levels') {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['grade-levels', schoolUuid.value] }),
        queryClient.invalidateQueries({ queryKey: ['school-profile', schoolUuid.value] }),
      ]);
    }
  },
});

async function confirmArchive(item: ConfigurationDto): Promise<void> {
  const confirmed = await requestConfirmation({
    title: `Archive this ${copy.value.singular}?`,
    message: 'Historical references will be preserved.',
    confirmLabel: 'Archive',
    tone: 'danger',
  });
  if (confirmed) archiveMutation.mutate(item);
}

function showRequirements(item: ConfigurationDto): void {
  if (isCurriculum(item)) selectedCurriculum.value = item;
}

function openRequirement(requirement: CurriculumRequirementApiRow | null = null): void {
  editingRequirement.value = requirement;
  requirementError.value = null;
  requirementForm.resetForm({
    values: requirement
      ? {
          subject_uuid: requirement.subject_uuid,
          grade_level_uuid: requirement.grade_level_uuid,
          required_instructional_minutes: requirement.required_instructional_minutes,
          meetings_per_week: requirement.meetings_per_week,
          meeting_duration_minutes: requirement.meeting_duration_minutes,
          consecutive_periods: requirement.consecutive_periods,
          required_room_type: requirement.required_room_type ?? '',
        }
      : requirementDefaults(),
  });
  requirementDrawerOpen.value = true;
}

function closeRequirementDrawer(): void {
  requirementDrawerOpen.value = false;
  editingRequirement.value = null;
  requirementError.value = null;
}

const submitRequirement = requirementForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !isCurriculum(selectedCurriculum.value)) return;
  requirementError.value = null;
  try {
    await saveCurriculumRequirement(
      schoolUuid.value,
      selectedCurriculum.value.version_uuid,
      editingRequirement.value?.uuid ?? null,
      values,
    );
    toast.success('Curriculum requirement saved.');
    closeRequirementDrawer();
    await queryClient.invalidateQueries({ queryKey: ['curriculum-requirements'] });
    await queryClient.invalidateQueries({ queryKey: ['academic-configurations'] });
  } catch (error) {
    requirementError.value =
      error instanceof Error ? error.message : 'The requirement could not be saved.';
  }
});

async function confirmArchiveRequirement(requirement: CurriculumRequirementApiRow): Promise<void> {
  if (!schoolUuid.value) return;
  const confirmed = await requestConfirmation({
    title: `Archive ${requirement.subject_name} requirement?`,
    message: 'This requirement will no longer apply to future schedule generation.',
    confirmLabel: 'Archive',
    tone: 'danger',
  });
  if (!confirmed) return;
  try {
    await archiveCurriculumRequirement(schoolUuid.value, requirement.uuid);
    toast.success('Curriculum requirement archived.');
    await queryClient.invalidateQueries({ queryKey: ['curriculum-requirements'] });
    await queryClient.invalidateQueries({ queryKey: ['academic-configurations'] });
  } catch (error) {
    requirementError.value = error instanceof Error ? error.message : 'Archive failed.';
  }
}

function itemKey(item: ConfigurationDto): string {
  return isCurriculum(item) ? item.version_uuid : item.uuid;
}

function itemTitle(item: ConfigurationDto): string {
  if (isGradeLevel(item)) return item.label;
  return item.name;
}

function itemSubtitle(item: ConfigurationDto): string {
  if (isGradeLevel(item)) {
    return `${item.stage === 'junior_high' ? 'Junior' : 'Senior'} high school · Grade ${item.grade_number}`;
  }
  if (isCurriculum(item)) {
    return `${item.version_label} · ${item.requirement_count} requirement${Number(item.requirement_count) === 1 ? '' : 's'}`;
  }
  return `${item.group_type.replace('_', ' ')} · ${item.section_names.join(', ')}`;
}

function optionSections(): SectionApiRow[] {
  return sectionsQuery.data.value?.items ?? [];
}

watch(gradeNumber, (value) => {
  if (props.kind === 'grade-levels' && !editing.value) label.value = `Grade ${String(value)}`;
});

watch(
  () => [props.kind, schoolUuid.value],
  () => {
    drawerOpen.value = false;
    requirementDrawerOpen.value = false;
    selectedCurriculum.value = null;
    editing.value = null;
  },
);
</script>

<template>
  <section :aria-labelledby="`${kind}-title`">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">
          Academic configuration
        </p>
        <h1 :id="`${kind}-title`" class="text-3xl font-bold text-slate-950 dark:text-white">
          {{ copy.title }}
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          {{ copy.description }}
        </p>
      </div>
      <BaseButton
        v-if="canManage && (kind !== 'grade-levels' || availableGradeNumbers.length)"
        :disabled="kind === 'grade-levels' && !configurationsQuery.isSuccess.value"
        @click="openCreate"
        ><Plus :size="17" />Add {{ copy.singular }}</BaseButton
      >
    </div>

    <AppAlert v-if="archiveMutation.error.value" tone="danger" class="mt-6">
      {{ archiveMutation.error.value.message }}
    </AppAlert>

    <div class="mt-8">
      <div
        v-if="configurationsQuery.isLoading.value"
        class="rounded-xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
      >
        Loading {{ copy.title.toLowerCase() }}…
      </div>
      <AppAlert v-else-if="configurationsQuery.error.value" tone="danger">
        {{ configurationsQuery.error.value.message }}
      </AppAlert>
      <DataTable
        v-else-if="configurationsQuery.data.value?.length"
        :caption="copy.title"
        :columns="configurationColumns"
        :total-label="`${configurationsQuery.data.value.length} ${copy.singular}${configurationsQuery.data.value.length === 1 ? '' : 's'}`"
      >
        <tr v-for="item in configurationsQuery.data.value" :key="itemKey(item)">
          <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
            {{ itemTitle(item) }}
          </td>
          <td class="px-5 py-4 capitalize text-slate-600 dark:text-slate-300">
            {{ itemSubtitle(item) }}
          </td>
          <td v-if="props.kind === 'curricula'" class="px-5 py-4">
            <div v-if="isCurriculum(item)" class="flex flex-wrap gap-2">
              <StatusBadge :tone="item.verification_status === 'verified' ? 'success' : 'neutral'">
                {{ item.verification_status.replace('_', ' ') }}
              </StatusBadge>
              <StatusBadge v-if="item.version_is_active" tone="success">Active version</StatusBadge>
            </div>
          </td>
          <td v-if="canManage" class="px-5 py-4 text-right">
            <TableActionMenu :label="`Actions for ${itemTitle(item)}`">
              <TableActionMenuItem
                v-if="isCurriculum(item)"
                label="Requirements"
                :icon="BookOpenCheck"
                @select="showRequirements(item)"
              />
              <TableActionMenuItem
                v-if="isCurriculum(item)"
                label="New version"
                :icon="Layers3"
                @select="openNewVersion(item)"
              />
              <TableActionMenuItem label="Edit" :icon="Pencil" @select="openEdit(item)" />
              <TableActionMenuItem
                label="Archive"
                :icon="Archive"
                tone="danger"
                @select="confirmArchive(item)"
              />
            </TableActionMenu>
          </td>
        </tr>
      </DataTable>
      <EmptyState
        v-else
        :title="`No ${copy.title.toLowerCase()} found`"
        :description="`Add the first ${copy.singular} to continue academic configuration.`"
      />
    </div>

    <section
      v-if="isCurriculum(selectedCurriculum)"
      class="mt-8 rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
      aria-labelledby="requirements-heading"
    >
      <div class="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h2 id="requirements-heading" class="text-lg font-bold text-slate-950 dark:text-white">
            {{ selectedCurriculum.name }} · {{ selectedCurriculum.version_label }}
          </h2>
          <p class="mt-1 text-sm text-slate-500">
            Weekly minutes, meeting cadence, and room constraints by grade and subject.
          </p>
        </div>
        <BaseButton v-if="canManage" size="sm" @click="openRequirement()"
          ><Plus :size="16" />Add requirement</BaseButton
        >
      </div>
      <div v-if="requirementsQuery.isLoading.value" class="mt-5 text-sm text-slate-500">
        Loading requirements…
      </div>
      <DataTable
        v-else-if="requirementsQuery.data.value?.length"
        class="mt-5"
        caption="Curriculum requirements"
        :columns="requirementColumns"
        :total-label="`${requirementsQuery.data.value.length} requirement${requirementsQuery.data.value.length === 1 ? '' : 's'}`"
        embedded
      >
        <tr v-for="requirement in requirementsQuery.data.value" :key="requirement.uuid">
          <td class="px-5 py-4 font-semibold text-slate-900 dark:text-white">
            {{ requirement.subject_code }} · {{ requirement.subject_name }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            Grade {{ requirement.grade_number }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ requirement.required_instructional_minutes }} min/week ·
            {{ requirement.meetings_per_week }} × {{ requirement.meeting_duration_minutes }} min
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ requirement.required_room_type || 'Any active room' }}
          </td>
          <td v-if="canManage" class="px-5 py-4 text-right">
            <TableActionMenu :label="`Actions for ${requirement.subject_name} requirement`">
              <TableActionMenuItem
                label="Edit"
                :accessible-label="`Edit ${requirement.subject_name} requirement`"
                :icon="Pencil"
                @select="openRequirement(requirement)"
              />
              <TableActionMenuItem
                label="Archive"
                :accessible-label="`Archive ${requirement.subject_name} requirement`"
                :icon="Archive"
                tone="danger"
                @select="confirmArchiveRequirement(requirement)"
              />
            </TableActionMenu>
          </td>
        </tr>
      </DataTable>
      <p v-else class="mt-5 rounded-lg bg-slate-50 p-4 text-sm text-slate-500 dark:bg-slate-950">
        No instructional requirements have been added to this version.
      </p>
    </section>

    <FormDrawer
      :open="drawerOpen"
      :title="`${createNewVersion ? 'Add version to' : editing ? 'Edit' : 'Add'} ${copy.singular}`"
      :description="`Changes apply only to ${context.activeSchool?.name ?? 'the selected school'}.`"
      :close-disabled="isSubmitting"
      @close="closeDrawer"
    >
      <form class="space-y-5" @submit="submitConfiguration">
        <template v-if="kind === 'grade-levels'">
          <label class="block"
            ><span class="form-label">Grade number</span
            ><select
              v-model="gradeNumber"
              class="form-input"
              :disabled="Boolean(editing)"
              :aria-invalid="Boolean(errors.grade_number)"
            >
              <option v-for="grade in gradeNumberOptions" :key="grade" :value="grade">
                Grade {{ grade }}
              </option></select
            ><span v-if="errors.grade_number" class="form-error">{{
              errors.grade_number
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">Display label</span
            ><input v-model="label" class="form-input" :aria-invalid="Boolean(errors.label)" /><span
              v-if="errors.label"
              class="form-error"
              >{{ errors.label }}</span
            ></label
          >
          <p
            class="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm text-slate-600 dark:border-slate-800 dark:bg-slate-900"
          >
            Grades 7–10 are classified as Junior High School; Grades 11–12 as Senior High School.
          </p>
        </template>
        <template v-else-if="kind === 'curricula'">
          <label class="block"
            ><span class="form-label">Curriculum name</span
            ><input v-model="name" class="form-input" :aria-invalid="Boolean(errors.name)" /><span
              v-if="errors.name"
              class="form-error"
              >{{ errors.name }}</span
            ></label
          >
          <label class="block"
            ><span class="form-label"
              >Description <span class="font-normal text-slate-400">(optional)</span></span
            ><textarea
              v-model="description"
              rows="3"
              class="form-input"
              :aria-invalid="Boolean(errors.description)"
            /><span v-if="errors.description" class="form-error">{{
              errors.description
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">Version label</span
            ><input
              v-model="versionLabel"
              class="form-input"
              :aria-invalid="Boolean(errors.version_label)"
              placeholder="SY 2026–2027"
            /><span v-if="errors.version_label" class="form-error">{{
              errors.version_label
            }}</span></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Effective from</span
              ><input
                v-model="effectiveFrom"
                type="date"
                class="form-input"
                :aria-invalid="Boolean(errors.effective_from)"
              /><span v-if="errors.effective_from" class="form-error">{{
                errors.effective_from
              }}</span></label
            ><label
              ><span class="form-label">Effective to</span
              ><input
                v-model="effectiveTo"
                type="date"
                class="form-input"
                :aria-invalid="Boolean(errors.effective_to)"
              /><span v-if="errors.effective_to" class="form-error">{{
                errors.effective_to
              }}</span></label
            >
          </div>
          <label class="block"
            ><span class="form-label">Verification status</span
            ><select
              v-model="verificationStatus"
              class="form-input"
              :aria-invalid="Boolean(errors.verification_status)"
            >
              <option value="unverified">Unverified configuration</option>
              <option value="sample">Sample only</option>
              <option value="pending_review">Pending review</option></select
            ><span v-if="errors.verification_status" class="form-error">{{
              errors.verification_status
            }}</span></label
          >
          <label class="block"
            ><span class="form-label"
              >Policy reference
              <span
                v-if="verificationStatus !== 'pending_review'"
                class="font-normal text-slate-400"
                >(optional)</span
              ></span
            ><input
              id="curriculum-policy-reference"
              v-model="policyReference"
              class="form-input"
              :aria-invalid="Boolean(errors.policy_reference)"
              :aria-describedby="
                errors.policy_reference
                  ? 'curriculum-policy-reference-error'
                  : 'curriculum-policy-reference-help'
              "
              placeholder="https://www.deped.gov.ph/..."
            /><span
              id="curriculum-policy-reference-help"
              class="mt-1 block text-xs leading-5 text-slate-500 dark:text-slate-400"
              >Pending review requires the exact official DepEd source URL supporting this
              version.</span
            ><span
              v-if="errors.policy_reference"
              id="curriculum-policy-reference-error"
              class="form-error"
              >{{ errors.policy_reference }}</span
            ></label
          >
          <label class="form-checkbox-row"
            ><input
              v-model="versionIsActive"
              type="checkbox"
              class="mt-1 size-4 rounded border-slate-300 text-brand-700"
              :aria-invalid="Boolean(errors.version_is_active)"
            /><span
              ><span class="block text-sm font-normal text-slate-900 dark:text-white"
                >Set as active version</span
              ><span class="mt-1 block text-sm text-slate-500"
                >Other versions of this curriculum become inactive.</span
              ></span
            ></label
          >
          <p
            class="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900 dark:border-amber-900 dark:bg-amber-950/45 dark:text-amber-100"
          >
            Configurations are not represented as official DepEd templates unless independently
            verified with a cited policy reference.
          </p>
        </template>
        <template v-else>
          <label class="block"
            ><span class="form-label">Group name</span
            ><input v-model="name" class="form-input" :aria-invalid="Boolean(errors.name)" /><span
              v-if="errors.name"
              class="form-error"
              >{{ errors.name }}</span
            ></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label"
                >Code
                <span class="font-normal text-slate-400">(suggested automatically)</span></span
              ><input
                v-model="code"
                class="form-input uppercase"
                placeholder="Generated from the group name"
                :aria-invalid="Boolean(errors.code)"
                @input="codeWasEdited = true"
              /><span v-if="errors.code" class="form-error">{{ errors.code }}</span></label
            ><label
              ><span class="form-label">Group type</span
              ><select
                v-model="groupType"
                class="form-input"
                :aria-invalid="Boolean(errors.group_type)"
              >
                <option value="cross_section">Cross-section</option>
                <option value="elective">Elective</option>
                <option value="subgroup">Subgroup</option>
                <option value="combined">Combined class</option></select
              ><span v-if="errors.group_type" class="form-error">{{
                errors.group_type
              }}</span></label
            >
          </div>
          <label class="block"
            ><span class="form-label">Academic term</span
            ><select
              v-model="academicTerm"
              class="form-input"
              :aria-invalid="Boolean(errors.academic_term_uuid)"
            >
              <option :value="null">All terms in active school year</option>
              <option
                v-if="context.activeSchool?.academic_term_uuid"
                :value="context.activeSchool.academic_term_uuid"
              >
                {{ context.activeSchool.academic_term_name }}
              </option></select
            ><span v-if="errors.academic_term_uuid" class="form-error">{{
              errors.academic_term_uuid
            }}</span></label
          >
          <fieldset
            class="form-control-frame rounded-lg border p-4"
            :aria-invalid="Boolean(errors.section_uuids)"
            :class="errors.section_uuids ? 'border-red-500 ring-4 ring-red-500/15' : ''"
          >
            <legend class="px-1 text-sm font-normal text-slate-700 dark:text-slate-300">
              Sections
            </legend>
            <div class="mt-2 grid gap-3 sm:grid-cols-2">
              <label
                v-for="section in optionSections()"
                :key="section.uuid"
                class="flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300"
                ><input
                  v-model="sectionUuids"
                  type="checkbox"
                  :value="section.uuid"
                  class="size-4 rounded border-slate-300 text-brand-700"
                  :aria-invalid="Boolean(errors.section_uuids)"
                />{{ section.name }} · Grade {{ section.grade_level }}</label
              >
            </div>
            <span v-if="errors.section_uuids" class="form-error">{{ errors.section_uuids }}</span>
          </fieldset>
        </template>
        <div
          v-if="submissionError"
          class="flex gap-2 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          <CircleAlert :size="17" class="shrink-0" />{{ submissionError }}
        </div>
        <div class="form-drawer-actions pt-4">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="closeDrawer"
            >Cancel</BaseButton
          ><BaseButton type="submit" :disabled="isSubmitting">{{
            isSubmitting
              ? editing && !createNewVersion
                ? 'Updating…'
                : 'Saving…'
              : editing && !createNewVersion
                ? 'Update'
                : 'Save'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>

    <FormDrawer
      :open="requirementDrawerOpen"
      :title="`${editingRequirement ? 'Edit' : 'Add'} curriculum requirement`"
      description="Instructional requirements feed scheduling readiness checks and solver constraints."
      :close-disabled="requirementForm.isSubmitting.value"
      @close="closeRequirementDrawer"
    >
      <form class="space-y-5" @submit="submitRequirement">
        <label class="block"
          ><span class="form-label">Subject</span
          ><select
            v-model="subjectUuid"
            class="form-input"
            :aria-invalid="Boolean(requirementForm.errors.value.subject_uuid)"
          >
            <option value="" disabled>Select a subject</option>
            <option
              v-for="subject in subjectsQuery.data.value?.items ?? []"
              :key="subject.uuid"
              :value="subject.uuid"
            >
              {{ 'code' in subject ? subject.code : '' }} · {{ subject.name }}
            </option></select
          ><span v-if="requirementForm.errors.value.subject_uuid" class="form-error">{{
            requirementForm.errors.value.subject_uuid
          }}</span></label
        >
        <label class="block"
          ><span class="form-label">Grade level</span
          ><select
            v-model="gradeLevelUuid"
            class="form-input"
            :aria-invalid="Boolean(requirementForm.errors.value.grade_level_uuid)"
          >
            <option value="" disabled>Select a grade level</option>
            <option
              v-for="grade in gradeLevelsQuery.data.value?.filter((item) => item.is_active) ?? []"
              :key="grade.uuid"
              :value="grade.uuid"
            >
              {{ grade.label }}
            </option></select
          ><span v-if="requirementForm.errors.value.grade_level_uuid" class="form-error">{{
            requirementForm.errors.value.grade_level_uuid
          }}</span></label
        >
        <label class="block"
          ><span class="form-label">Required instructional minutes per week</span
          ><input
            v-model="requiredMinutes"
            type="number"
            min="1"
            max="10000"
            class="form-input"
            :aria-invalid="Boolean(requirementForm.errors.value.required_instructional_minutes)"
          /><span
            v-if="requirementForm.errors.value.required_instructional_minutes"
            class="form-error"
            >{{ requirementForm.errors.value.required_instructional_minutes }}</span
          ></label
        >
        <div class="grid gap-4 sm:grid-cols-2">
          <label
            ><span class="form-label">Meetings per week</span
            ><input
              v-model="meetingsPerWeek"
              type="number"
              min="1"
              max="20"
              class="form-input"
              :aria-invalid="Boolean(requirementForm.errors.value.meetings_per_week)"
            /><span v-if="requirementForm.errors.value.meetings_per_week" class="form-error">{{
              requirementForm.errors.value.meetings_per_week
            }}</span></label
          ><label
            ><span class="form-label">Meeting duration</span
            ><select
              v-model="meetingDuration"
              class="form-input"
              :aria-invalid="Boolean(requirementForm.errors.value.meeting_duration_minutes)"
            >
              <option
                v-for="duration in SUPPORTED_MEETING_DURATIONS"
                :key="duration"
                :value="duration"
              >
                {{ duration }} minutes
              </option></select
            ><span
              v-if="requirementForm.errors.value.meeting_duration_minutes"
              class="form-error"
              >{{ requirementForm.errors.value.meeting_duration_minutes }}</span
            ></label
          >
        </div>
        <label class="block"
          ><span class="form-label">Consecutive periods</span
          ><input
            v-model="consecutivePeriods"
            type="number"
            min="1"
            max="6"
            class="form-input"
            :aria-invalid="Boolean(requirementForm.errors.value.consecutive_periods)"
          /><span v-if="requirementForm.errors.value.consecutive_periods" class="form-error">{{
            requirementForm.errors.value.consecutive_periods
          }}</span></label
        >
        <label class="block"
          ><span class="form-label"
            >Required room type <span class="font-normal text-slate-400">(optional)</span></span
          ><input
            v-model="requiredRoomType"
            class="form-input"
            :aria-invalid="Boolean(requirementForm.errors.value.required_room_type)"
          /><span v-if="requirementForm.errors.value.required_room_type" class="form-error">{{
            requirementForm.errors.value.required_room_type
          }}</span></label
        >
        <div
          v-if="requirementError"
          class="flex gap-2 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          <CircleAlert :size="17" class="shrink-0" />{{ requirementError }}
        </div>
        <div class="form-drawer-actions pt-4">
          <BaseButton
            variant="secondary"
            :disabled="requirementForm.isSubmitting.value"
            @click="closeRequirementDrawer"
            >Cancel</BaseButton
          ><BaseButton type="submit" :disabled="requirementForm.isSubmitting.value">{{
            requirementForm.isSubmitting.value
              ? editingRequirement
                ? 'Updating…'
                : 'Saving…'
              : editingRequirement
                ? 'Update'
                : 'Save'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>
  </section>
</template>
