<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { Archive, CalendarDays, CircleAlert, Pencil, Plus } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useDebouncedSearch } from '@/shared/composables/useDebouncedSearch';
import { useToast } from '@/shared/composables/useToast';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { listGradeLevels } from '@/features/academic-config/services/configurationApi';
import { useContextStore } from '@/features/settings/stores/context';
import { suggestBusinessCode } from '@/shared/lib/businessCode';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import {
  DEFAULT_SUBJECT_COLOR,
  normalizeSubjectColor,
  selectUnusedSubjectColor,
} from '@/shared/academic-catalog/subjectColors';
import {
  resourceFormSchema,
  type ResourceFormValues,
  type ResourceKind,
} from '@/shared/academic-catalog/resource';
import {
  archiveResource,
  isRoom,
  isSection,
  isSubject,
  listAllSubjectColors,
  listResources,
  saveResource,
  type ResourceDto,
} from '@/shared/academic-catalog/resourcesService';

const props = defineProps<{ kind: ResourceKind }>();
const PAGE_SIZE = 10;
const context = useContextStore();
const queryClient = useQueryClient();
const page = ref(1);
const { searchInput, search, resetSearch } = useDebouncedSearch({
  onSearch: () => {
    page.value = 1;
  },
});
const drawerOpen = ref(false);
const editing = ref<ResourceDto | null>(null);
const submissionError = ref<string | null>(null);
const colorSelectionError = ref<string | null>(null);
const toast = useToast();
const { requestConfirmation } = useConfirmationDialog();
const codeWasEdited = ref(false);
const schoolUuid = computed(() => context.activeSchoolUuid);
const schoolYearUuid = computed(() => context.activeSchoolYearUuid);
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canManage = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);
const canViewSchedules = computed(() =>
  roles.value.some((role) =>
    ['school_administrator', 'school_scheduler', 'principal', 'department_head'].includes(role),
  ),
);
const hasScheduleView = computed(() => props.kind === 'sections' || props.kind === 'rooms');
const showActions = computed(
  () => canManage.value || (canViewSchedules.value && hasScheduleView.value),
);
const resourceColumns = computed(() => [
  { key: 'name', label: 'Name' },
  { key: 'code', label: 'Code' },
  { key: 'details', label: 'Details' },
  ...(showActions.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);

const copy = computed(() => {
  const definitions = {
    departments: {
      title: 'Departments',
      singular: 'department',
      description: 'Organize teachers and subjects into authorized academic departments.',
    },
    subjects: {
      title: 'Subjects',
      singular: 'subject',
      description: 'Maintain the school subject catalog and room requirements.',
    },
    sections: {
      title: 'Sections',
      singular: 'section',
      description: 'Manage Grade 7–12 sections for the active school year.',
    },
    rooms: {
      title: 'Classrooms',
      singular: 'room',
      description: 'Configure rooms, laboratories, capacities, and facility types.',
    },
  } as const;
  return definitions[props.kind];
});

const resourcesQuery = useQuery({
  queryKey: computed(() => [
    'academic-resources',
    props.kind,
    schoolUuid.value,
    schoolYearUuid.value,
    search.value,
    page.value,
  ]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading resources.');
    return listResources({
      kind: props.kind,
      schoolUuid: schoolUuid.value,
      schoolYearUuid: schoolYearUuid.value,
      search: search.value,
      page: page.value,
      pageSize: PAGE_SIZE,
    });
  },
  enabled: computed(() =>
    Boolean(schoolUuid.value && (props.kind !== 'sections' || schoolYearUuid.value)),
  ),
});

const departmentsQuery = useQuery({
  queryKey: computed(() => ['resource-department-options', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading departments.');
    return listResources({
      kind: 'departments',
      schoolUuid: schoolUuid.value,
      schoolYearUuid: schoolYearUuid.value,
      search: '',
      page: 1,
      pageSize: 100,
    });
  },
  enabled: computed(() =>
    Boolean(schoolUuid.value && props.kind === 'subjects' && drawerOpen.value),
  ),
});

const subjectColorsQuery = useQuery({
  queryKey: computed(() => ['subject-display-colors', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before choosing a subject color.');
    return listAllSubjectColors(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && props.kind === 'subjects')),
});

const gradeLevelsQuery = useQuery({
  queryKey: computed(() => ['grade-levels', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    return listGradeLevels(schoolUuid.value);
  },
  enabled: computed(() =>
    Boolean(schoolUuid.value && props.kind === 'sections' && drawerOpen.value),
  ),
});
const activeGrades = computed(
  () => gradeLevelsQuery.data.value?.filter((grade) => grade.is_active) ?? [],
);
const historicalSection = computed(() => {
  const section = editing.value;
  if (!section || !isSection(section) || !gradeLevelsQuery.isSuccess.value) return null;
  return activeGrades.value.some((grade) => grade.uuid === section.grade_level_uuid)
    ? null
    : section;
});
const gradeSelectionUnavailable = computed(
  () =>
    props.kind === 'sections' &&
    (!gradeLevelsQuery.isSuccess.value || (!activeGrades.value.length && !historicalSection.value)),
);

const totalPages = computed(() =>
  Math.max(1, Math.ceil((resourcesQuery.data.value?.total ?? 0) / PAGE_SIZE)),
);

const initialValues = (subjectColor: string = DEFAULT_SUBJECT_COLOR): ResourceFormValues => ({
  kind: props.kind,
  name: '',
  code: '',
  department_uuid: null,
  required_room_type: '',
  color: subjectColor,
  grade_level_uuid: null,
  student_count: 0,
  room_type: '',
  capacity: 40,
});

const { defineField, errors, handleSubmit, isSubmitting, resetForm, setFieldError } = useForm({
  validationSchema: toTypedSchema(resourceFormSchema),
  initialValues: initialValues(),
});
const [name] = defineField('name');
const [code] = defineField('code');
const [departmentUuid] = defineField('department_uuid');
const [requiredRoomType] = defineField('required_room_type');
const [color] = defineField('color');
const [gradeLevelUuid] = defineField('grade_level_uuid');
const [studentCount] = defineField('student_count');
const [roomType] = defineField('room_type');
const [capacity] = defineField('capacity');

function readErrorMessage(error: unknown): string | null {
  if (error instanceof Error) return error.message;
  if (
    typeof error === 'object' &&
    error !== null &&
    'message' in error &&
    typeof error.message === 'string'
  ) {
    return error.message;
  }
  return null;
}

async function openCreate(): Promise<void> {
  editing.value = null;
  codeWasEdited.value = false;
  submissionError.value = null;
  colorSelectionError.value = null;

  let subjectColor: string = DEFAULT_SUBJECT_COLOR;
  if (props.kind === 'subjects') {
    const result = await subjectColorsQuery.refetch();
    if (result.error) {
      colorSelectionError.value =
        result.error instanceof Error
          ? result.error.message
          : 'Subject colors could not be loaded.';
      return;
    }
    subjectColor = selectUnusedSubjectColor(result.data ?? []);
  }

  resetForm({ values: initialValues(subjectColor) });
  drawerOpen.value = true;
}

function openEdit(resource: ResourceDto): void {
  editing.value = resource;
  codeWasEdited.value = true;
  submissionError.value = null;
  resetForm({
    values: {
      ...initialValues(),
      name: resource.name,
      code: 'code' in resource ? (resource.code ?? '') : '',
      department_uuid: isSubject(resource) ? resource.department_uuid : null,
      required_room_type: isSubject(resource) ? (resource.required_room_type ?? '') : '',
      color: isSubject(resource) ? resource.color : DEFAULT_SUBJECT_COLOR,
      grade_level_uuid: isSection(resource) ? resource.grade_level_uuid : null,
      student_count: isSection(resource) ? resource.student_count : 0,
      room_type: isRoom(resource) ? resource.room_type : '',
      capacity: isRoom(resource) ? resource.capacity : 40,
    },
  });
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  editing.value = null;
  submissionError.value = null;
}

const submitResource = handleSubmit(async (values) => {
  if (!schoolUuid.value || gradeSelectionUnavailable.value) return;
  submissionError.value = null;
  try {
    if (values.kind === 'subjects') {
      const result = await subjectColorsQuery.refetch();
      if (result.error) throw result.error;

      const selectedColor = normalizeSubjectColor(values.color);
      const originalColor =
        editing.value && isSubject(editing.value)
          ? normalizeSubjectColor(editing.value.color)
          : null;
      const colorIsUnchanged = originalColor === selectedColor;
      const colorIsUsed = (result.data ?? []).some(
        (usedColor) => normalizeSubjectColor(usedColor) === selectedColor,
      );

      if (!colorIsUnchanged && colorIsUsed) {
        setFieldError('color', 'Choose a color that is not used by another subject.');
        return;
      }
    }

    await saveResource(schoolUuid.value, schoolYearUuid.value, editing.value?.uuid ?? null, values);
    toast.success(
      `${copy.value.singular[0]?.toUpperCase()}${copy.value.singular.slice(1)} ${
        editing.value ? 'updated' : 'created'
      }.`,
    );
    closeDrawer();
    await queryClient.invalidateQueries({ queryKey: ['academic-resources', props.kind] });
    if (props.kind === 'subjects') {
      await queryClient.invalidateQueries({
        queryKey: ['subject-display-colors', schoolUuid.value],
      });
      await queryClient.invalidateQueries({ queryKey: ['subject-records', schoolUuid.value] });
    }
    if (props.kind === 'departments') {
      await queryClient.invalidateQueries({ queryKey: ['departments', schoolUuid.value] });
      await queryClient.invalidateQueries({
        queryKey: ['resource-department-options', schoolUuid.value],
      });
    }
  } catch (error) {
    const message = readErrorMessage(error);
    if (
      values.kind === 'subjects' &&
      message === 'Subject display color is already used by another active subject'
    ) {
      setFieldError('color', 'Another subject began using this color. Choose another color.');
      return;
    }
    submissionError.value = message ?? 'The resource could not be saved.';
  }
});

const archiveMutation = useMutation({
  mutationFn: async (resource: ResourceDto) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await archiveResource(props.kind, schoolUuid.value, resource.uuid);
    return resource;
  },
  onSuccess: async (resource) => {
    toast.success(`${resource.name} was archived.`);
    await queryClient.invalidateQueries({ queryKey: ['academic-resources', props.kind] });
    if (props.kind === 'subjects') {
      await queryClient.invalidateQueries({
        queryKey: ['subject-display-colors', schoolUuid.value],
      });
      await queryClient.invalidateQueries({ queryKey: ['subject-records', schoolUuid.value] });
    }
  },
});

async function confirmArchive(resource: ResourceDto): Promise<void> {
  const confirmed = await requestConfirmation({
    title: `Archive ${resource.name}?`,
    message: 'Existing historical references will be preserved.',
    confirmLabel: 'Archive',
    tone: 'danger',
  });
  if (confirmed) archiveMutation.mutate(resource);
}

function secondaryText(resource: ResourceDto): string {
  if (isSection(resource))
    return `Grade ${resource.grade_level} · ${resource.student_count} students`;
  if (isRoom(resource)) return `${resource.room_type} · capacity ${resource.capacity}`;
  if (isSubject(resource)) return resource.required_room_type || 'No required room type';
  return resource.code || 'No code';
}

watch(name, (value) => {
  if (!editing.value && !codeWasEdited.value) {
    code.value = suggestBusinessCode(value);
  }
});

watch(
  () => [props.kind, schoolUuid.value],
  () => {
    page.value = 1;
    resetSearch();
    closeDrawer();
    colorSelectionError.value = null;
  },
);
</script>

<template>
  <section :aria-labelledby="`${kind}-title`">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">School management</p>
        <h1
          :id="`${kind}-title`"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          {{ copy.title }}
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          {{ copy.description }}
        </p>
      </div>
      <div class="flex flex-col gap-2 sm:flex-row">
        <div class="w-full sm:w-72" role="search">
          <label class="sr-only" :for="`${kind}-search`">Search {{ copy.title }}</label>
          <input
            :id="`${kind}-search`"
            v-model="searchInput"
            type="search"
            autocomplete="off"
            class="form-input !mt-0"
            placeholder="Search"
          />
        </div>
        <BaseButton
          v-if="canManage"
          :disabled="kind === 'subjects' && subjectColorsQuery.isFetching.value"
          @click="openCreate"
          ><Plus :size="17" />Add {{ copy.singular }}</BaseButton
        >
      </div>
    </div>

    <AppAlert v-if="archiveMutation.error.value" tone="danger" class="mt-6">
      {{ archiveMutation.error.value.message }}
    </AppAlert>
    <AppAlert v-if="colorSelectionError" tone="danger" class="mt-6">
      {{ colorSelectionError }}
    </AppAlert>

    <div class="mt-8">
      <div
        v-if="resourcesQuery.isLoading.value"
        class="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
      >
        Loading {{ copy.title.toLowerCase() }}…
      </div>
      <AppAlert v-else-if="resourcesQuery.error.value" tone="danger">
        {{ resourcesQuery.error.value.message }}
      </AppAlert>
      <DataTable
        v-else-if="resourcesQuery.data.value?.items.length"
        :caption="copy.title"
        :columns="resourceColumns"
        :total-label="`${resourcesQuery.data.value.total} ${copy.singular}${resourcesQuery.data.value.total === 1 ? '' : 's'}`"
        :page="page"
        :total-pages="totalPages"
        @previous="page--"
        @next="page++"
      >
        <tr v-for="resource in resourcesQuery.data.value.items" :key="resource.uuid">
          <td class="px-5 py-4">
            <div class="flex min-w-0 items-center gap-2">
              <span
                v-if="isSubject(resource)"
                class="size-3 shrink-0 rounded-full border border-black/10"
                :style="{ backgroundColor: resource.color }"
                aria-hidden="true"
              />
              <span class="truncate font-semibold text-slate-900 dark:text-white">
                {{ resource.name }}
              </span>
            </div>
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ 'code' in resource && resource.code ? resource.code : '—' }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ secondaryText(resource) }}
          </td>
          <td v-if="showActions" class="px-5 py-4 text-right">
            <TableActionMenu :label="`Actions for ${resource.name}`">
              <TableActionMenuItem
                v-if="canViewSchedules && hasScheduleView"
                label="View schedule"
                :accessible-label="`View schedule for ${resource.name}`"
                :icon="CalendarDays"
                :to="{
                  name: 'schedule-views',
                  query: {
                    view: kind === 'sections' ? 'section' : 'room',
                    resource: resource.uuid,
                  },
                }"
              />
              <TableActionMenuItem
                v-if="canManage"
                label="Edit"
                :icon="Pencil"
                @select="openEdit(resource)"
              />
              <TableActionMenuItem
                v-if="canManage"
                label="Archive"
                :icon="Archive"
                tone="danger"
                @select="confirmArchive(resource)"
              />
            </TableActionMenu>
          </td>
        </tr>
      </DataTable>
      <EmptyState
        v-else
        :title="`No ${copy.title.toLowerCase()} found`"
        :description="`Add the first ${copy.singular} or adjust the current search.`"
      />
    </div>

    <FormDrawer
      :open="drawerOpen"
      :title="`${editing ? 'Edit' : 'Add'} ${copy.singular}`"
      :description="`Changes apply only to ${context.activeSchool?.name ?? 'the selected school'}.`"
      :close-disabled="isSubmitting"
      @close="closeDrawer"
    >
      <form id="resource-form" class="space-y-5" @submit="submitResource">
        <label class="block">
          <span class="form-label">Name</span>
          <input
            id="resource-name"
            v-model="name"
            class="form-input"
            autocomplete="off"
            :aria-invalid="Boolean(errors.name)"
          />
          <span v-if="errors.name" class="form-error">{{ errors.name }}</span>
        </label>
        <label class="block">
          <span class="form-label">
            Code
            <span class="font-normal text-slate-400">(suggested automatically)</span>
          </span>
          <input
            id="resource-code"
            v-model="code"
            class="form-input"
            autocomplete="off"
            :placeholder="
              kind === 'subjects'
                ? 'Generated from the name; replace with an official code if needed'
                : 'Generated from the name'
            "
            :aria-invalid="Boolean(errors.code)"
            @input="codeWasEdited = true"
          />
          <span v-if="errors.code" class="form-error">{{ errors.code }}</span>
        </label>
        <template v-if="kind === 'subjects'">
          <label class="block">
            <span class="form-label"
              >Department <span class="font-normal text-slate-400">(optional)</span></span
            >
            <select
              v-model="departmentUuid"
              class="form-input"
              :aria-invalid="Boolean(errors.department_uuid)"
            >
              <option :value="null">No department</option>
              <option
                v-for="department in departmentsQuery.data.value?.items ?? []"
                :key="department.uuid"
                :value="department.uuid"
              >
                {{ department.name }}
              </option>
            </select>
            <span v-if="errors.department_uuid" class="form-error">{{
              errors.department_uuid
            }}</span>
          </label>
          <label class="block">
            <span class="form-label"
              >Required room type <span class="font-normal text-slate-400">(optional)</span></span
            >
            <input
              v-model="requiredRoomType"
              class="form-input"
              :aria-invalid="Boolean(errors.required_room_type)"
            />
            <span v-if="errors.required_room_type" class="form-error">{{
              errors.required_room_type
            }}</span>
          </label>
          <label class="block">
            <span class="form-label">Display color</span>
            <input
              v-model="color"
              type="color"
              class="form-input h-11 p-1"
              :aria-invalid="Boolean(errors.color)"
            />
            <span v-if="errors.color" class="form-error">{{ errors.color }}</span>
          </label>
        </template>
        <div v-if="kind === 'sections'" class="grid gap-4 sm:grid-cols-2">
          <label class="block">
            <span class="form-label">Grade level</span>
            <select
              id="section-grade-level"
              v-model="gradeLevelUuid"
              class="form-input"
              :disabled="gradeSelectionUnavailable"
              :aria-invalid="Boolean(errors.grade_level_uuid)"
              :aria-describedby="errors.grade_level_uuid ? 'section-grade-error' : undefined"
            >
              <option :value="null" disabled>Select a grade level</option>
              <option v-if="historicalSection" :value="historicalSection.grade_level_uuid">
                Grade {{ historicalSection.grade_level }} (current assignment)
              </option>
              <option v-for="grade in activeGrades" :key="grade.uuid" :value="grade.uuid">
                {{ grade.label }}
              </option>
            </select>
            <span v-if="errors.grade_level_uuid" id="section-grade-error" class="form-error">
              {{ errors.grade_level_uuid }}
            </span>
          </label>
          <label class="block">
            <span class="form-label">Student count</span>
            <input
              v-model="studentCount"
              type="number"
              min="0"
              max="500"
              class="form-input"
              :aria-invalid="Boolean(errors.student_count)"
            />
            <span v-if="errors.student_count" class="form-error">{{ errors.student_count }}</span>
          </label>
        </div>
        <p
          v-if="kind === 'sections' && gradeLevelsQuery.isPending.value"
          role="status"
          class="text-sm text-slate-600"
        >
          Loading grade levels…
        </p>
        <AppAlert v-if="kind === 'sections' && gradeLevelsQuery.isError.value" tone="danger">
          {{ gradeLevelsQuery.error.value?.message }}
          <BaseButton
            type="button"
            variant="secondary"
            size="sm"
            @click="gradeLevelsQuery.refetch()"
          >
            Retry
          </BaseButton>
        </AppAlert>
        <AppAlert
          v-else-if="
            kind === 'sections' && gradeLevelsQuery.isSuccess.value && gradeSelectionUnavailable
          "
          tone="info"
        >
          Add an active grade in Grade Levels before creating sections.
        </AppAlert>
        <template v-if="kind === 'rooms'">
          <label class="block">
            <span class="form-label">Room type</span>
            <input
              v-model="roomType"
              class="form-input"
              :aria-invalid="Boolean(errors.room_type)"
              placeholder="Regular classroom, Science laboratory…"
            />
            <span v-if="errors.room_type" class="form-error">{{ errors.room_type }}</span>
          </label>
          <label class="block">
            <span class="form-label">Capacity</span>
            <input
              v-model="capacity"
              type="number"
              min="1"
              max="1000"
              class="form-input"
              :aria-invalid="Boolean(errors.capacity)"
            />
            <span v-if="errors.capacity" class="form-error">{{ errors.capacity }}</span>
          </label>
        </template>
        <div
          v-if="submissionError"
          class="flex gap-2 rounded-lg bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          <CircleAlert :size="17" class="shrink-0" />{{ submissionError }}
        </div>
        <div class="form-drawer-actions pt-4">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="closeDrawer"
            >Cancel</BaseButton
          >
          <BaseButton type="submit" :disabled="isSubmitting || gradeSelectionUnavailable">{{
            isSubmitting ? (editing ? 'Updating…' : 'Saving…') : editing ? 'Update' : 'Save'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>
  </section>
</template>
