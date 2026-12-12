<script setup lang="ts">
import { computed, watch } from 'vue';
import { useQuery } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { listTeachers } from '@/features/teachers/services/teachersService';
import { teacherLoadSchema, type TeacherLoadValues } from '../schemas/input';
import { getTeacherLoadPolicy, saveTeacherLoad } from '../services/schedulingInputsService';
import { useSchedulingInputContext } from '../composables/useSchedulingInputContext';

const loadDrawerOpen = defineModel<boolean>('open', { required: true });
const { schoolUuid, canManage, toast, submissionError, refresh } = useSchedulingInputContext();
const loadPolicyQuery = useQuery({
  queryKey: computed(() => ['teacher-load-policy', schoolUuid.value]),
  queryFn: () => getTeacherLoadPolicy(schoolUuid.value ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && canManage.value && loadDrawerOpen.value)),
});

const teachersQuery = useQuery({
  queryKey: computed(() => ['scheduling-teacher-options', schoolUuid.value]),
  queryFn: () => listTeachers({ school_uuid: schoolUuid.value ?? '', page: 1, page_size: 100 }),
  enabled: computed(() => Boolean(schoolUuid.value && loadDrawerOpen.value)),
});
function loadDefaults(): TeacherLoadValues {
  return {
    teacher_uuid: '',
    max_daily_minutes: 360,
    max_weekly_minutes: 1800,
    policy_applies: loadPolicyQuery.data.value?.policy_applies ?? true,
    overload_authorization_reference: '',
  };
}
const loadForm = useForm({
  validationSchema: toTypedSchema(teacherLoadSchema),
  initialValues: loadDefaults(),
});
const [loadTeacher] = loadForm.defineField('teacher_uuid');
const [maxDailyMinutes] = loadForm.defineField('max_daily_minutes');
const [maxWeeklyMinutes] = loadForm.defineField('max_weekly_minutes');
const [overloadAuthorizationReference] = loadForm.defineField('overload_authorization_reference');
const loadPolicy = computed(() => loadPolicyQuery.data.value);
const overloadRequested = computed(
  () =>
    Boolean(loadPolicy.value?.policy_applies) &&
    (Number(maxDailyMinutes.value) > (loadPolicy.value?.ordinary_daily_minutes ?? 360) ||
      Number(maxWeeklyMinutes.value) > (loadPolicy.value?.ordinary_weekly_minutes ?? 1800)),
);
const maximumDailyMinutes = computed(() =>
  loadPolicy.value?.policy_applies ? loadPolicy.value.overload_daily_ceiling_minutes : 1440,
);
const maximumWeeklyMinutes = computed(() =>
  loadPolicy.value?.policy_applies ? loadPolicy.value.overload_weekly_ceiling_minutes : 10000,
);

watch(
  () => loadPolicy.value?.policy_applies,
  (policyApplies) => {
    if (loadDrawerOpen.value && policyApplies !== undefined) {
      loadForm.setFieldValue('policy_applies', policyApplies);
    }
  },
);

watch(loadDrawerOpen, (open) => {
  if (open) {
    submissionError.value = null;
    loadForm.resetForm({ values: loadDefaults() });
  }
});
function closeLoadDrawer(): void {
  loadDrawerOpen.value = false;
  submissionError.value = null;
}
const submitLoad = loadForm.handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  try {
    submissionError.value = null;
    await saveTeacherLoad(schoolUuid.value, values);
    toast.success('Teacher load limits updated.');
    closeLoadDrawer();
    await refresh();
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The teacher load limits could not be saved.';
  }
});
</script>

<template>
  <FormDrawer
    :open="loadDrawerOpen"
    title="Teacher load limits"
    description="Set maximum scheduled instructional minutes for readiness checks and solver constraints."
    :close-disabled="loadForm.isSubmitting.value"
    @close="closeLoadDrawer"
    ><form class="space-y-5" @submit="submitLoad">
      <AppAlert v-if="loadPolicyQuery.error.value" tone="danger" role="alert">
        {{ loadPolicyQuery.error.value.message }}
      </AppAlert>
      <AppAlert v-else-if="loadPolicy?.policy_applies" title="Reviewed DepEd workload policy">
        Ordinary classroom teaching is limited to
        {{ loadPolicy.ordinary_daily_minutes }} minutes per day and
        {{ loadPolicy.ordinary_weekly_minutes.toLocaleString() }} minutes per week. An approved
        overload may raise this only to {{ loadPolicy.overload_daily_ceiling_minutes }} minutes per
        day and {{ loadPolicy.overload_weekly_ceiling_minutes.toLocaleString() }} minutes per week.
        <a
          :href="loadPolicy.source_url"
          class="ml-1 font-semibold underline underline-offset-2"
          target="_blank"
          rel="noreferrer"
          >Review {{ loadPolicy.source_reference }}</a
        >.
      </AppAlert>
      <AppAlert v-else-if="loadPolicy" title="School-defined workload policy">
        The reviewed DepEd public-school workload envelope does not automatically apply to this
        school type. Configure limits according to the school's approved policy.
      </AppAlert>
      <label class="block"
        ><span class="form-label">Teacher</span
        ><select
          id="teacher-load-teacher"
          v-model="loadTeacher"
          class="form-input"
          :aria-invalid="Boolean(loadForm.errors.value.teacher_uuid)"
          :aria-describedby="
            loadForm.errors.value.teacher_uuid ? 'teacher-load-teacher-error' : undefined
          "
        >
          <option value="" disabled>Select a teacher</option>
          <option
            v-for="teacher in teachersQuery.data.value?.teachers ?? []"
            :key="teacher.uuid"
            :value="teacher.uuid"
          >
            {{ teacher.last_name }}, {{ teacher.first_name }}
          </option></select
        ><span
          v-if="loadForm.errors.value.teacher_uuid"
          id="teacher-load-teacher-error"
          class="form-error"
          >{{ loadForm.errors.value.teacher_uuid }}</span
        ></label
      ><label class="block"
        ><span class="form-label">Maximum daily minutes</span
        ><input
          id="teacher-max-daily-minutes"
          v-model="maxDailyMinutes"
          type="number"
          min="30"
          :max="maximumDailyMinutes"
          class="form-input"
          :aria-invalid="Boolean(loadForm.errors.value.max_daily_minutes)"
          :aria-describedby="
            loadForm.errors.value.max_daily_minutes ? 'teacher-max-daily-minutes-error' : undefined
          "
        /><span
          v-if="loadForm.errors.value.max_daily_minutes"
          id="teacher-max-daily-minutes-error"
          class="form-error"
          >{{ loadForm.errors.value.max_daily_minutes }}</span
        ></label
      ><label class="block"
        ><span class="form-label">Maximum weekly minutes</span
        ><input
          id="teacher-max-weekly-minutes"
          v-model="maxWeeklyMinutes"
          type="number"
          min="30"
          :max="maximumWeeklyMinutes"
          class="form-input"
          :aria-invalid="Boolean(loadForm.errors.value.max_weekly_minutes)"
          :aria-describedby="
            loadForm.errors.value.max_weekly_minutes
              ? 'teacher-max-weekly-minutes-error'
              : undefined
          "
        /><span
          v-if="loadForm.errors.value.max_weekly_minutes"
          id="teacher-max-weekly-minutes-error"
          class="form-error"
          >{{ loadForm.errors.value.max_weekly_minutes }}</span
        ></label
      ><label v-if="overloadRequested" class="block"
        ><span class="form-label">Approved overload authorization reference</span
        ><textarea
          id="teacher-overload-authorization-reference"
          v-model="overloadAuthorizationReference"
          rows="3"
          maxlength="250"
          class="form-input"
          :aria-invalid="Boolean(loadForm.errors.value.overload_authorization_reference)"
          :aria-describedby="
            loadForm.errors.value.overload_authorization_reference
              ? 'teacher-overload-authorization-reference-error'
              : 'teacher-overload-authorization-reference-help'
          "
        ></textarea
        ><span
          id="teacher-overload-authorization-reference-help"
          class="mt-1 block text-xs leading-5 text-slate-500 dark:text-slate-400"
          >Enter the approved memorandum, designation, or other auditable authorization. Do not
          include salary or sensitive personnel details.</span
        ><span
          v-if="loadForm.errors.value.overload_authorization_reference"
          id="teacher-overload-authorization-reference-error"
          class="form-error"
          >{{ loadForm.errors.value.overload_authorization_reference }}</span
        ></label
      >
      <div v-if="submissionError" class="form-error" role="alert">{{ submissionError }}</div>
      <div class="form-drawer-actions pt-3">
        <BaseButton
          variant="secondary"
          :disabled="loadForm.isSubmitting.value"
          @click="closeLoadDrawer"
          >Cancel</BaseButton
        ><BaseButton type="submit" :disabled="loadForm.isSubmitting.value">{{
          loadForm.isSubmitting.value ? 'Updating…' : 'Update'
        }}</BaseButton>
      </div>
    </form></FormDrawer
  >
</template>
