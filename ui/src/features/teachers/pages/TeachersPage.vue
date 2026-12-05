<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  Archive,
  BookCheck,
  CalendarDays,
  CircleAlert,
  ImagePlus,
  Link2,
  Pencil,
  UserPlus,
} from 'lucide-vue-next';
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
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { createTeacherSchema, teacherPhotoSchema } from '../schemas/teacher';
import {
  archiveTeacher,
  createTeacher,
  listDepartments,
  listTeachers,
  removeTeacherPhoto,
  updateTeacher,
  uploadTeacherPhoto,
  type TeacherDto,
} from '../services/teachersService';
import { useContextStore } from '@/features/settings/stores/context';
import TeacherSpecializationsDrawer from '../components/TeacherSpecializationsDrawer.vue';
import TeacherAccountLinkDrawer from '@/features/teacher-portal/components/TeacherAccountLinkDrawer.vue';
import TeacherAvatar from '@/shared/components/ui/TeacherAvatar.vue';
import { useTeacherPhotoUrls } from '../composables/useTeacherPhotoUrls';

const PAGE_SIZE = 10;
const context = useContextStore();
const queryClient = useQueryClient();
const schoolUuid = computed(() => context.activeSchoolUuid);
const { teacherPhotoUrlFor } = useTeacherPhotoUrls(schoolUuid);
const page = ref(1);
const { searchInput, search, resetSearch } = useDebouncedSearch({
  onSearch: () => {
    page.value = 1;
  },
});
const drawerOpen = ref(false);
const editingTeacher = ref<TeacherDto | null>(null);
const qualificationsTeacher = ref<TeacherDto | null>(null);
const accountLinkTeacher = ref<TeacherDto | null>(null);
const submissionError = ref<string | null>(null);
const photoFile = ref<File | null>(null);
const localPhotoPreviewUrl = ref<string | null>(null);
const photoPreviewFailed = ref(false);
const photoInput = ref<HTMLInputElement | null>(null);
const isPhotoDragActive = ref(false);
const toast = useToast();
const { requestConfirmation } = useConfirmationDialog();
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canCreate = computed(() => roles.value.includes('school_administrator'));
const canManage = computed(() => roles.value.includes('school_administrator'));
const canManageQualifications = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);
const canViewSchedules = computed(() =>
  roles.value.some((role) =>
    ['school_administrator', 'school_scheduler', 'principal'].includes(role),
  ),
);
const showActions = computed(
  () => canManage.value || canManageQualifications.value || canViewSchedules.value,
);
const teacherColumns = computed(() => [
  { key: 'name', label: 'Name' },
  { key: 'employee-number', label: 'Employee no.' },
  { key: 'email', label: 'Email' },
  ...(showActions.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);

const teachersQuery = useQuery({
  queryKey: computed(() => ['teachers', schoolUuid.value, search.value, page.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading teachers.');
    return listTeachers({
      school_uuid: schoolUuid.value,
      search: search.value,
      page: page.value,
      page_size: PAGE_SIZE,
    });
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const departmentsQuery = useQuery({
  queryKey: computed(() => ['departments', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading departments.');
    return listDepartments(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && canCreate.value)),
});

const totalPages = computed(() =>
  Math.max(1, Math.ceil((teachersQuery.data.value?.total ?? 0) / PAGE_SIZE)),
);

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(createTeacherSchema),
  initialValues: {
    school_uuid: schoolUuid.value ?? '',
    department_uuid: null,
    employee_number: '',
    first_name: '',
    middle_name: '',
    last_name: '',
    email: '',
    remove_photo: false,
  },
});
const [departmentUuid] = defineField('department_uuid');
const [employeeNumber] = defineField('employee_number');
const [firstName] = defineField('first_name');
const [middleName] = defineField('middle_name');
const [lastName] = defineField('last_name');
const [email] = defineField('email');
const [removePhoto] = defineField('remove_photo');

const teacherPhotoPreviewUrl = computed(
  () =>
    localPhotoPreviewUrl.value ??
    (editingTeacher.value ? teacherPhotoUrlFor(editingTeacher.value.uuid) : null),
);

function releaseLocalPhotoPreview(): void {
  if (!localPhotoPreviewUrl.value) return;
  URL.revokeObjectURL(localPhotoPreviewUrl.value);
  localPhotoPreviewUrl.value = null;
}

watch(photoFile, (file) => {
  releaseLocalPhotoPreview();
  photoPreviewFailed.value = false;
  if (file) localPhotoPreviewUrl.value = URL.createObjectURL(file);
});

watch(teacherPhotoPreviewUrl, () => {
  photoPreviewFailed.value = false;
});

onBeforeUnmount(releaseLocalPhotoPreview);

function resetTeacherForm(): void {
  editingTeacher.value = null;
  photoFile.value = null;
  isPhotoDragActive.value = false;
  if (photoInput.value) photoInput.value.value = '';
  resetForm({
    values: {
      school_uuid: schoolUuid.value ?? '',
      department_uuid: null,
      employee_number: '',
      first_name: '',
      middle_name: '',
      last_name: '',
      email: '',
      remove_photo: false,
    },
  });
  drawerOpen.value = false;
}

function openCreate(): void {
  resetTeacherForm();
  drawerOpen.value = true;
}

function startEditing(teacher: TeacherDto): void {
  editingTeacher.value = teacher;
  submissionError.value = null;
  photoFile.value = null;
  resetForm({
    values: {
      school_uuid: teacher.school_uuid,
      department_uuid: teacher.department_uuid,
      employee_number: teacher.employee_number ?? '',
      first_name: teacher.first_name,
      middle_name: teacher.middle_name ?? '',
      last_name: teacher.last_name,
      email: teacher.email ?? '',
      remove_photo: false,
    },
  });
  drawerOpen.value = true;
}

function setPhotoFile(file: File | null, input?: HTMLInputElement): void {
  if (!file) return;
  const result = teacherPhotoSchema.safeParse(file);
  if (!result.success) {
    photoFile.value = null;
    submissionError.value = result.error.issues[0]?.message ?? 'The teacher photo is invalid.';
    if (input) input.value = '';
    return;
  }
  submissionError.value = null;
  photoFile.value = file;
}

function selectPhoto(event: Event): void {
  const input = event.target;
  if (!(input instanceof HTMLInputElement)) return;
  setPhotoFile(input.files?.[0] ?? null, input);
}

function openPhotoPicker(): void {
  if (isSubmitting.value) return;
  photoInput.value?.click();
}

function handlePhotoKeydown(event: KeyboardEvent): void {
  if (event.key !== 'Enter' && event.key !== ' ') return;
  event.preventDefault();
  openPhotoPicker();
}

function handlePhotoDragover(event: DragEvent): void {
  if (isSubmitting.value) return;
  event.preventDefault();
  if (event.dataTransfer) event.dataTransfer.dropEffect = 'copy';
  isPhotoDragActive.value = true;
}

function handlePhotoDragleave(event: DragEvent): void {
  const currentTarget = event.currentTarget;
  const relatedTarget = event.relatedTarget;
  if (
    currentTarget instanceof HTMLElement &&
    relatedTarget instanceof Node &&
    currentTarget.contains(relatedTarget)
  ) {
    return;
  }
  isPhotoDragActive.value = false;
}

function handlePhotoDrop(event: DragEvent): void {
  event.preventDefault();
  isPhotoDragActive.value = false;
  if (isSubmitting.value) return;
  setPhotoFile(event.dataTransfer?.files[0] ?? null);
}

function openQualifications(teacher: TeacherDto): void {
  qualificationsTeacher.value = teacher;
}

function qualificationsSaved(message: string): void {
  qualificationsTeacher.value = null;
  toast.success(message);
}

function openAccountLink(teacher: TeacherDto): void {
  accountLinkTeacher.value = teacher;
}

function accountLinkSaved(message: string): void {
  accountLinkTeacher.value = null;
  toast.success(message);
}

const onSubmit = handleSubmit(async (values) => {
  submissionError.value = null;
  try {
    const isEditing = Boolean(editingTeacher.value);
    const teacher = editingTeacher.value
      ? await updateTeacher(editingTeacher.value.uuid, values)
      : await createTeacher(values);
    if (!schoolUuid.value) throw new Error('Select a school before uploading a photo.');
    if (photoFile.value) {
      await uploadTeacherPhoto(schoolUuid.value, teacher.uuid, photoFile.value);
    } else if (isEditing && values.remove_photo) {
      await removeTeacherPhoto(schoolUuid.value, teacher.uuid);
    }
    const action = editingTeacher.value ? 'updated' : 'created';
    toast.success(`${teacher.first_name} ${teacher.last_name} was ${action}.`);
    resetTeacherForm();
    await queryClient.invalidateQueries({ queryKey: ['teachers', schoolUuid.value] });
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Teacher save failed.';
  }
});

const archiveMutation = useMutation({
  mutationFn: async (teacher: TeacherDto) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await archiveTeacher(schoolUuid.value, teacher.uuid);
    return teacher;
  },
  onSuccess: async (teacher) => {
    toast.success(`${teacher.first_name} ${teacher.last_name} was archived.`);
    await queryClient.invalidateQueries({ queryKey: ['teachers', schoolUuid.value] });
  },
});

async function confirmArchive(teacher: TeacherDto): Promise<void> {
  const confirmed = await requestConfirmation({
    title: `Archive ${teacher.first_name} ${teacher.last_name}?`,
    message: 'The teacher will no longer appear in active scheduling records.',
    confirmLabel: 'Archive',
    tone: 'danger',
  });
  if (confirmed) archiveMutation.mutate(teacher);
}

watch(schoolUuid, () => {
  page.value = 1;
  resetSearch();
  resetTeacherForm();
});
</script>

<template>
  <section aria-labelledby="teachers-title">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">School management</p>
        <h1
          id="teachers-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Teachers
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Create, search, update, and archive tenant-scoped teacher records for
          {{ context.activeSchool?.name ?? 'the selected school' }}.
        </p>
      </div>
      <div class="flex w-full flex-col gap-2 sm:flex-row lg:max-w-xl">
        <div class="flex-1" role="search">
          <label class="sr-only" for="teacher-search">Search teachers</label>
          <input
            id="teacher-search"
            v-model="searchInput"
            type="search"
            autocomplete="off"
            class="form-input !mt-0"
            placeholder="Search by name or employee number"
          />
        </div>
        <BaseButton v-if="canCreate" @click="openCreate"
          ><UserPlus :size="17" />Add teacher</BaseButton
        >
      </div>
    </div>

    <AppAlert v-if="archiveMutation.error.value" tone="danger" class="mt-6">
      {{ archiveMutation.error.value.message }}
    </AppAlert>

    <div class="mt-8">
      <div>
        <div
          v-if="teachersQuery.isLoading.value"
          class="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
        >
          Loading teachers…
        </div>
        <AppAlert v-else-if="teachersQuery.error.value" tone="danger">
          {{ teachersQuery.error.value.message }}
        </AppAlert>
        <DataTable
          v-else-if="teachersQuery.data.value?.teachers.length"
          caption="Teachers"
          :columns="teacherColumns"
          :total-label="`${teachersQuery.data.value.total} teacher${teachersQuery.data.value.total === 1 ? '' : 's'}`"
          :page="page"
          :total-pages="totalPages"
          @previous="page--"
          @next="page++"
        >
          <tr v-for="teacher in teachersQuery.data.value.teachers" :key="teacher.uuid">
            <td class="px-5 py-4 text-slate-900 dark:text-white">
              <div class="flex items-center gap-3">
                <TeacherAvatar
                  :name="`${teacher.first_name} ${teacher.last_name}`"
                  :src="teacherPhotoUrlFor(teacher.uuid)"
                  size="sm"
                />
                <span class="font-semibold">{{ teacher.first_name }} {{ teacher.last_name }}</span>
              </div>
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ teacher.employee_number || '—' }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ teacher.email || '—' }}
            </td>
            <td v-if="showActions" class="px-5 py-4 text-right">
              <TableActionMenu :label="`Actions for ${teacher.first_name} ${teacher.last_name}`">
                <TableActionMenuItem
                  v-if="canViewSchedules"
                  label="View schedule"
                  :icon="CalendarDays"
                  :to="{
                    name: 'schedule-views',
                    query: { view: 'teacher', resource: teacher.uuid },
                  }"
                />
                <TableActionMenuItem
                  v-if="canManage"
                  label="Link portal account"
                  :icon="Link2"
                  @select="openAccountLink(teacher)"
                />
                <TableActionMenuItem
                  v-if="canManageQualifications"
                  label="Manage qualifications"
                  :icon="BookCheck"
                  @select="openQualifications(teacher)"
                />
                <TableActionMenuItem
                  v-if="canManage"
                  label="Edit"
                  :icon="Pencil"
                  @select="startEditing(teacher)"
                />
                <TableActionMenuItem
                  v-if="canManage"
                  label="Archive"
                  :icon="Archive"
                  tone="danger"
                  @select="confirmArchive(teacher)"
                />
              </TableActionMenu>
            </td>
          </tr>
        </DataTable>
        <EmptyState
          v-else
          title="No teachers found"
          description="Create the first teacher for this school or adjust the current search."
        />
      </div>
    </div>

    <FormDrawer
      :open="drawerOpen"
      :title="editingTeacher ? 'Edit teacher' : 'Add teacher'"
      description="The active school is applied automatically."
      :close-disabled="isSubmitting"
      @close="resetTeacherForm"
    >
      <form class="space-y-5" @submit="onSubmit">
        <fieldset :disabled="isSubmitting" class="space-y-4 disabled:opacity-60">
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
                v-for="department in departmentsQuery.data.value ?? []"
                :key="department.uuid"
                :value="department.uuid"
              >
                {{ department.name }}{{ department.code ? ` (${department.code})` : '' }}
              </option>
            </select>
            <span v-if="errors.department_uuid" class="form-error">{{
              errors.department_uuid
            }}</span>
          </label>
          <label class="block">
            <span class="form-label"
              >Employee number <span class="font-normal text-slate-400">(optional)</span></span
            >
            <input
              v-model="employeeNumber"
              autocomplete="off"
              class="form-input"
              :aria-invalid="Boolean(errors.employee_number)"
            />
            <span v-if="errors.employee_number" class="form-error">{{
              errors.employee_number
            }}</span>
          </label>
          <div class="grid gap-4 sm:grid-cols-2">
            <label class="block">
              <span class="form-label">First name</span>
              <input
                v-model="firstName"
                autocomplete="given-name"
                class="form-input"
                :aria-invalid="Boolean(errors.first_name)"
              />
              <span v-if="errors.first_name" class="form-error">{{ errors.first_name }}</span>
            </label>
            <label class="block">
              <span class="form-label">Last name</span>
              <input
                v-model="lastName"
                autocomplete="family-name"
                class="form-input"
                :aria-invalid="Boolean(errors.last_name)"
              />
              <span v-if="errors.last_name" class="form-error">{{ errors.last_name }}</span>
            </label>
          </div>
          <label class="block">
            <span class="form-label"
              >Middle name <span class="font-normal text-slate-400">(optional)</span></span
            >
            <input
              v-model="middleName"
              autocomplete="additional-name"
              class="form-input"
              :aria-invalid="Boolean(errors.middle_name)"
            />
            <span v-if="errors.middle_name" class="form-error">{{ errors.middle_name }}</span>
          </label>
          <label class="block">
            <span class="form-label"
              >Email <span class="font-normal text-slate-400">(optional)</span></span
            >
            <input
              v-model="email"
              type="email"
              autocomplete="email"
              class="form-input"
              :aria-invalid="Boolean(errors.email)"
            />
            <span v-if="errors.email" class="form-error">{{ errors.email }}</span>
          </label>
          <div class="rounded-xl border border-slate-200 p-4 dark:border-slate-700">
            <span class="form-label">Teacher photo</span>
            <div
              role="button"
              tabindex="0"
              :aria-label="
                photoFile
                  ? `Selected teacher photo: ${photoFile.name}`
                  : teacherPhotoPreviewUrl && !photoPreviewFailed
                    ? 'Replace the teacher photo'
                    : 'Choose or drop a teacher photo'
              "
              aria-describedby="teacher-photo-help"
              :aria-disabled="isSubmitting"
              class="mt-2 rounded-xl border-2 border-dashed p-5 text-center transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500 focus-visible:ring-offset-2 motion-reduce:transition-none dark:focus-visible:ring-offset-slate-900"
              :class="
                isPhotoDragActive
                  ? 'border-brand-600 bg-brand-50 dark:border-brand-400 dark:bg-brand-950/40'
                  : 'border-slate-300 bg-slate-50 hover:border-brand-500 hover:bg-brand-50/60 dark:border-slate-700 dark:bg-slate-950 dark:hover:border-brand-400 dark:hover:bg-brand-950/30'
              "
              @click="openPhotoPicker"
              @keydown="handlePhotoKeydown"
              @dragover="handlePhotoDragover"
              @dragleave="handlePhotoDragleave"
              @drop="handlePhotoDrop"
            >
              <input
                id="teacher-photo-input"
                ref="photoInput"
                type="file"
                accept="image/png,image/jpeg,image/webp"
                class="sr-only"
                tabindex="-1"
                aria-label="Teacher photo file"
                @click.stop
                @change="selectPhoto"
              />
              <img
                v-if="teacherPhotoPreviewUrl && !photoPreviewFailed"
                :src="teacherPhotoPreviewUrl"
                alt="Teacher photo preview"
                class="mx-auto size-24 rounded-xl border border-slate-200 object-cover shadow-sm dark:border-slate-700"
                @error="photoPreviewFailed = true"
              />
              <ImagePlus
                v-else
                :size="24"
                aria-hidden="true"
                class="mx-auto text-brand-600 dark:text-brand-400"
              />
              <p class="mt-2 text-sm font-semibold text-slate-900 dark:text-white">
                {{
                  teacherPhotoPreviewUrl && !photoPreviewFailed
                    ? 'Click to replace or drag and drop'
                    : 'Click to choose or drag and drop'
                }}
              </p>
              <p id="teacher-photo-help" class="mt-1 text-xs text-slate-500 dark:text-slate-400">
                PNG, JPEG, or WebP up to 2 MB.
              </p>
              <p
                v-if="photoFile"
                class="mt-2 truncate text-xs text-slate-600 dark:text-slate-300"
                aria-live="polite"
              >
                Selected: {{ photoFile.name }}
              </p>
            </div>
            <label
              v-if="editingTeacher?.photo_asset_uuid"
              class="mt-3 flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300"
            >
              <input
                v-model="removePhoto"
                type="checkbox"
                class="size-4 rounded border-slate-300 text-brand-700"
              />
              Remove the current photo
            </label>
          </div>
        </fieldset>
        <div
          v-if="submissionError"
          class="flex gap-2 rounded-lg bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          <CircleAlert :size="17" class="shrink-0" />{{ submissionError }}
        </div>
        <div class="form-drawer-actions pt-4">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="resetTeacherForm"
            >Cancel</BaseButton
          >
          <BaseButton
            type="submit"
            :disabled="isSubmitting || (Boolean(editingTeacher) && !canManage)"
          >
            {{
              isSubmitting
                ? editingTeacher
                  ? 'Updating…'
                  : 'Saving…'
                : editingTeacher
                  ? 'Update'
                  : 'Save'
            }}
          </BaseButton>
        </div>
      </form>
    </FormDrawer>

    <TeacherSpecializationsDrawer
      :open="Boolean(qualificationsTeacher)"
      :school-uuid="schoolUuid"
      :teacher="qualificationsTeacher"
      @close="qualificationsTeacher = null"
      @saved="qualificationsSaved"
    />
    <TeacherAccountLinkDrawer
      :open="Boolean(accountLinkTeacher)"
      :school-uuid="schoolUuid"
      :teacher="accountLinkTeacher"
      @close="accountLinkTeacher = null"
      @saved="accountLinkSaved"
    />
  </section>
</template>
