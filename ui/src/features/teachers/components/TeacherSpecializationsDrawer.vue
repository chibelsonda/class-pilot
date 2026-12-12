<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useQuery } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { BookCheck, Search } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import type { UUID } from '@/shared/schemas/identifiers';
import { teacherSpecializationsSchema } from '../schemas/specializations';
import {
  listTeacherSpecializationOptions,
  saveTeacherSpecializations,
  type TeacherDto,
} from '../services/teachersService';

const props = defineProps<{
  open: boolean;
  schoolUuid: UUID | null;
  teacher: TeacherDto | null;
}>();
const emit = defineEmits<{ close: []; saved: [message: string] }>();
const search = ref('');
const submissionError = ref<string | null>(null);

const optionsQuery = useQuery({
  queryKey: computed(() => [
    'teacher-specializations',
    props.schoolUuid,
    props.teacher?.uuid ?? null,
  ]),
  queryFn: () => {
    if (!props.schoolUuid || !props.teacher) throw new Error('Select a teacher first.');
    return listTeacherSpecializationOptions(props.schoolUuid, props.teacher.uuid);
  },
  enabled: computed(() => Boolean(props.open && props.schoolUuid && props.teacher)),
});

const { errors, handleSubmit, isSubmitting, resetForm, setFieldValue, values } = useForm({
  validationSchema: toTypedSchema(teacherSpecializationsSchema),
  initialValues: { subject_uuids: [] as UUID[] },
});

watch(
  () => optionsQuery.data.value,
  (options) => {
    if (!options || !props.open) return;
    resetForm({
      values: {
        subject_uuids: options
          .filter((option) => option.is_selected)
          .map((option) => option.subject_uuid),
      },
    });
  },
  { immediate: true },
);

watch(
  () => props.open,
  (open) => {
    if (!open) return;
    search.value = '';
    submissionError.value = null;
  },
);

const filteredOptions = computed(() => {
  const needle = search.value.trim().toLocaleLowerCase();
  const options = optionsQuery.data.value ?? [];
  if (!needle) return options;
  return options.filter((option) =>
    [option.subject_code, option.subject_name, option.department_name ?? '']
      .join(' ')
      .toLocaleLowerCase()
      .includes(needle),
  );
});

function toggleSubject(subjectUuid: UUID, checked: boolean): void {
  const selected = new Set(values.subject_uuids ?? []);
  if (checked) selected.add(subjectUuid);
  else selected.delete(subjectUuid);
  setFieldValue('subject_uuids', [...selected]);
}

function close(): void {
  if (!isSubmitting.value) emit('close');
}

const onSubmit = handleSubmit(async (formValues) => {
  if (!props.schoolUuid || !props.teacher) return;
  submissionError.value = null;
  try {
    await saveTeacherSpecializations(
      props.schoolUuid,
      props.teacher.uuid,
      formValues.subject_uuids,
    );
    emit(
      'saved',
      `Qualifications for ${props.teacher.first_name} ${props.teacher.last_name} were updated.`,
    );
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'Qualifications could not be saved.';
  }
});
</script>

<template>
  <FormDrawer
    :open="open"
    title="Subject qualifications"
    :description="
      teacher
        ? `Select the subjects ${teacher.first_name} ${teacher.last_name} is authorized to teach.`
        : ''
    "
    :close-disabled="isSubmitting"
    @close="close"
  >
    <form class="space-y-5" @submit="onSubmit">
      <div
        class="rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm leading-6 text-amber-900 dark:border-amber-900 dark:bg-amber-950/45 dark:text-amber-100"
      >
        Scheduling readiness treats these qualifications as mandatory. Assignments are never used as
        implicit proof of qualification.
      </div>

      <label class="block">
        <span class="form-label">Find a subject</span>
        <span class="relative block">
          <Search
            class="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
            :size="16"
          />
          <input
            v-model="search"
            class="form-input pl-10"
            placeholder="Code, name, or department"
          />
        </span>
      </label>

      <div
        v-if="optionsQuery.isLoading.value"
        class="rounded-xl border border-slate-200 p-5 text-sm text-slate-500 dark:border-slate-800"
      >
        Loading subject catalog…
      </div>
      <div
        v-else-if="optionsQuery.error.value"
        class="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-700"
        role="alert"
      >
        {{ optionsQuery.error.value.message }}
      </div>
      <fieldset
        v-else
        class="form-control-frame max-h-[52vh] space-y-2 overflow-y-auto rounded-xl border p-3"
        :aria-invalid="Boolean(errors.subject_uuids)"
        :class="errors.subject_uuids ? 'border-red-500 bg-red-50/40 dark:bg-red-950/45' : ''"
      >
        <legend class="sr-only">Qualified subjects</legend>
        <label
          v-for="option in filteredOptions"
          :key="option.subject_uuid"
          class="flex cursor-pointer items-start gap-3 rounded-lg border border-transparent p-3 hover:border-slate-200 hover:bg-slate-50 dark:hover:border-slate-700 dark:hover:bg-slate-800"
        >
          <input
            type="checkbox"
            class="mt-0.5 size-4 rounded border-slate-300 text-brand-700 focus:ring-brand-600"
            :checked="values.subject_uuids?.includes(option.subject_uuid)"
            @change="
              toggleSubject(option.subject_uuid, ($event.target as HTMLInputElement).checked)
            "
          />
          <span class="min-w-0">
            <span class="block text-sm font-bold text-slate-900 dark:text-white"
              >{{ option.subject_code }} · {{ option.subject_name }}</span
            >
            <span class="mt-0.5 block text-xs text-slate-500">{{
              option.department_name ?? 'No department'
            }}</span>
          </span>
        </label>
        <p v-if="!filteredOptions.length" class="p-4 text-center text-sm text-slate-500">
          No matching subjects.
        </p>
      </fieldset>
      <span v-if="errors.subject_uuids" class="form-error">{{ errors.subject_uuids }}</span>

      <div
        v-if="submissionError"
        class="flex gap-2 rounded-xl bg-red-50 p-4 text-sm text-red-700"
        role="alert"
      >
        <BookCheck class="mt-0.5 shrink-0" :size="17" />{{ submissionError }}
      </div>

      <div class="form-drawer-actions border-t border-slate-200 pt-5 dark:border-slate-700">
        <BaseButton type="button" variant="secondary" :disabled="isSubmitting" @click="close"
          >Cancel</BaseButton
        >
        <BaseButton type="submit" :disabled="isSubmitting || optionsQuery.isLoading.value">{{
          isSubmitting ? 'Updating…' : 'Update'
        }}</BaseButton>
      </div>
    </form>
  </FormDrawer>
</template>
