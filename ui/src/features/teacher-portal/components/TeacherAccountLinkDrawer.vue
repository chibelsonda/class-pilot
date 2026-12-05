<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import type { TeacherDto } from '@/features/teachers/services/teachersService';
import { teacherAccountLinkSchema } from '../schemas/portal';
import {
  listTeacherAccountLinkOptions,
  setTeacherAccountLink,
} from '../services/teacherPortalService';

const props = defineProps<{
  open: boolean;
  schoolUuid: string | null;
  teacher: TeacherDto | null;
}>();
const emit = defineEmits<{ close: []; saved: [message: string] }>();
const queryClient = useQueryClient();
const submissionError = ref<string | null>(null);

const optionsQuery = useQuery({
  queryKey: computed(() => ['teacher-account-link-options', props.schoolUuid, props.teacher?.uuid]),
  queryFn: () => {
    if (!props.schoolUuid || !props.teacher) throw new Error('Select a teacher first.');
    return listTeacherAccountLinkOptions(props.schoolUuid, props.teacher.uuid);
  },
  enabled: computed(() => Boolean(props.open && props.schoolUuid && props.teacher)),
});

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(teacherAccountLinkSchema),
  initialValues: { membership_uuid: '' },
});
const [membershipUuid] = defineField('membership_uuid');

watch(
  () => optionsQuery.data.value,
  (options) => {
    if (!props.open || !options) return;
    resetForm({
      values: {
        membership_uuid:
          options.find((option) => option.is_linked_to_teacher)?.membership_uuid ?? '',
      },
    });
  },
  { immediate: true },
);

watch(
  () => props.open,
  (open) => {
    if (open) submissionError.value = null;
  },
);

function close(): void {
  if (isSubmitting.value) return;
  emit('close');
}

const save = handleSubmit(async (values) => {
  if (!props.schoolUuid || !props.teacher) return;
  submissionError.value = null;
  try {
    await setTeacherAccountLink(props.schoolUuid, props.teacher.uuid, values);
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['teacher-account-link-options'] }),
      queryClient.invalidateQueries({ queryKey: ['teachers', props.schoolUuid] }),
    ]);
    emit(
      'saved',
      values.membership_uuid
        ? `${props.teacher.first_name}'s portal account was linked.`
        : `${props.teacher.first_name}'s portal account was unlinked.`,
    );
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'The account link failed.';
  }
});
</script>

<template>
  <FormDrawer
    :open="open"
    title="Link teacher portal account"
    :description="
      teacher
        ? `Connect ${teacher.first_name} ${teacher.last_name} to an active member with the Teacher role.`
        : undefined
    "
    :close-disabled="isSubmitting"
    @close="close"
  >
    <div v-if="optionsQuery.isLoading.value" class="text-sm text-slate-500">
      Loading eligible school members…
    </div>
    <AppAlert v-else-if="optionsQuery.error.value" tone="danger">
      {{ optionsQuery.error.value.message }}
    </AppAlert>
    <form v-else class="space-y-5" @submit="save">
      <AppAlert tone="info">
        The linked member receives access only to this teacher's published program and personal
        portal records. Internal user identifiers are never exposed.
      </AppAlert>
      <label class="block">
        <span class="form-label">School member</span>
        <select
          v-model="membershipUuid"
          class="form-input"
          :aria-invalid="Boolean(errors.membership_uuid)"
        >
          <option value="">No linked account</option>
          <option
            v-for="option in optionsQuery.data.value ?? []"
            :key="option.membership_uuid"
            :value="option.membership_uuid"
            :disabled="Boolean(option.linked_teacher_uuid && !option.is_linked_to_teacher)"
          >
            {{ option.display_name }} — {{ option.email }}
            {{
              option.linked_teacher_uuid && !option.is_linked_to_teacher
                ? `(linked to ${option.linked_teacher_name})`
                : ''
            }}
          </option>
        </select>
        <span v-if="errors.membership_uuid" class="form-error">{{ errors.membership_uuid }}</span>
        <p class="mt-2 text-xs leading-5 text-slate-500">
          Add the Teacher role from Members and invitations before linking an account here.
        </p>
      </label>
      <AppAlert v-if="submissionError" tone="danger">{{ submissionError }}</AppAlert>
      <div class="form-drawer-actions pt-2">
        <BaseButton variant="secondary" :disabled="isSubmitting" @click="close">Cancel</BaseButton>
        <BaseButton type="submit" :disabled="isSubmitting">
          {{ isSubmitting ? 'Updating…' : 'Update' }}
        </BaseButton>
      </div>
    </form>
  </FormDrawer>
</template>
