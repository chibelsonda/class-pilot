<script setup lang="ts">
import { computed, ref } from 'vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { Archive, CheckCircle2, Pencil, Plus, SlidersHorizontal } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useToast } from '@/shared/composables/useToast';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { useContextStore } from '@/features/settings/stores/context';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import type { SchedulingPolicyProfileApiRow } from '@/shared/types/database';
import {
  policyPresetValues,
  schedulingPolicySchema,
  type SchedulingPolicyValues,
} from '../schemas/policy';
import {
  archiveSchedulingPolicy,
  assignSchedulingPolicy,
  listSchedulingPolicies,
  saveSchedulingPolicy,
} from '../services/policiesService';

const context = useContextStore();
const queryClient = useQueryClient();
const toast = useToast();
const { requestConfirmation } = useConfirmationDialog();
const schoolUuid = computed(() => context.activeSchoolUuid);
const termUuid = computed(() => context.activeSchool?.academic_term_uuid ?? null);
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canManage = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);
const drawerOpen = ref(false);
const editing = ref<SchedulingPolicyProfileApiRow | null>(null);
const submissionError = ref<string | null>(null);
const policyColumns = computed(() => [
  { key: 'name', label: 'Profile' },
  { key: 'preset', label: 'Preset' },
  { key: 'consecutive', label: 'Max consecutive' },
  { key: 'weights', label: 'Key weights' },
  { key: 'status', label: 'Status' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);

const policiesQuery = useQuery({
  queryKey: computed(() => ['scheduling-policies', schoolUuid.value, termUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !termUuid.value)
      throw new Error('Select an active academic term first.');
    return listSchedulingPolicies(schoolUuid.value, termUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});

const defaults: SchedulingPolicyValues = {
  name: '',
  optimization_preset: 'balanced',
  max_consecutive_periods: 4,
  ...policyPresetValues.balanced,
};

const { defineField, errors, handleSubmit, isSubmitting, resetForm, setValues } = useForm({
  validationSchema: toTypedSchema(schedulingPolicySchema),
  initialValues: defaults,
});
const [name] = defineField('name');
const [optimizationPreset] = defineField('optimization_preset');
const [maxConsecutivePeriods] = defineField('max_consecutive_periods');
const weightFields = {
  minimize_teacher_gaps_weight: defineField('minimize_teacher_gaps_weight')[0],
  minimize_section_gaps_weight: defineField('minimize_section_gaps_weight')[0],
  distribute_subjects_weight: defineField('distribute_subjects_weight')[0],
  minimize_room_transfers_weight: defineField('minimize_room_transfers_weight')[0],
  preferred_periods_weight: defineField('preferred_periods_weight')[0],
  reduce_consecutive_weight: defineField('reduce_consecutive_weight')[0],
  designated_rooms_weight: defineField('designated_rooms_weight')[0],
  balance_early_late_weight: defineField('balance_early_late_weight')[0],
  preserve_existing_weight: defineField('preserve_existing_weight')[0],
};

const weightDefinitions: Array<{ key: keyof typeof weightFields; label: string; help: string }> = [
  {
    key: 'minimize_teacher_gaps_weight',
    label: 'Teacher vacant periods',
    help: 'Reduce avoidable gaps in each teacher’s day.',
  },
  {
    key: 'minimize_section_gaps_weight',
    label: 'Section vacant periods',
    help: 'Keep each section’s instructional day compact.',
  },
  {
    key: 'distribute_subjects_weight',
    label: 'Subject distribution',
    help: 'Spread recurring subject meetings across the week.',
  },
  {
    key: 'minimize_room_transfers_weight',
    label: 'Room transfers',
    help: 'Reduce back-to-back room changes for teachers.',
  },
  {
    key: 'preferred_periods_weight',
    label: 'Preferred periods',
    help: 'Honor teacher preferred availability when possible.',
  },
  {
    key: 'reduce_consecutive_weight',
    label: 'Consecutive teaching',
    help: 'Reduce long uninterrupted teaching blocks.',
  },
  {
    key: 'designated_rooms_weight',
    label: 'Designated rooms',
    help: 'Prefer an assignment’s configured classroom.',
  },
  {
    key: 'balance_early_late_weight',
    label: 'Early/late balance',
    help: 'Avoid repeatedly placing resources at day edges.',
  },
  {
    key: 'preserve_existing_weight',
    label: 'Preserve existing entries',
    help: 'Keep locked or prior placements during regeneration.',
  },
];

function openCreate(): void {
  editing.value = null;
  submissionError.value = null;
  resetForm({ values: defaults });
  drawerOpen.value = true;
}

function openEdit(policy: SchedulingPolicyProfileApiRow): void {
  editing.value = policy;
  submissionError.value = null;
  resetForm({ values: { ...policy } });
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  editing.value = null;
}

function applyPreset(): void {
  const preset = optimizationPreset.value;
  if (preset === 'custom') return;
  setValues({ ...policyPresetValues[preset] });
}

const onSubmit = handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  submissionError.value = null;
  try {
    await saveSchedulingPolicy(schoolUuid.value, editing.value?.uuid ?? null, values);
    toast.success(`${values.name} was ${editing.value ? 'updated' : 'created'}.`);
    closeDrawer();
    await queryClient.invalidateQueries({ queryKey: ['scheduling-policies', schoolUuid.value] });
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Policy could not be saved.';
  }
});

const activateMutation = useMutation({
  mutationFn: async (policy: SchedulingPolicyProfileApiRow) => {
    if (!schoolUuid.value || !termUuid.value)
      throw new Error('Select an active academic term first.');
    await assignSchedulingPolicy(schoolUuid.value, termUuid.value, policy.uuid);
    return policy;
  },
  onSuccess: async (policy) => {
    toast.success(
      `${policy.name} is now active for ${context.activeSchool?.academic_term_name ?? 'the selected term'}.`,
    );
    await queryClient.invalidateQueries({ queryKey: ['scheduling-policies', schoolUuid.value] });
  },
});

const archiveMutation = useMutation({
  mutationFn: async (policy: SchedulingPolicyProfileApiRow) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await archiveSchedulingPolicy(schoolUuid.value, policy.uuid);
    return policy;
  },
  onSuccess: async (policy) => {
    toast.success(`${policy.name} was archived.`);
    await queryClient.invalidateQueries({ queryKey: ['scheduling-policies', schoolUuid.value] });
  },
});

async function confirmArchive(policy: SchedulingPolicyProfileApiRow): Promise<void> {
  const confirmed = await requestConfirmation({
    title: 'Archive policy profile?',
    message: `${policy.name} will no longer be available for future scheduling configuration.`,
    confirmLabel: 'Archive',
    tone: 'danger',
  });
  if (confirmed) archiveMutation.mutate(policy);
}

function presetLabel(value: SchedulingPolicyProfileApiRow['optimization_preset']): string {
  return value.replaceAll('_', ' ').replace(/^./, (character) => character.toUpperCase());
}
</script>

<template>
  <section aria-labelledby="scheduling-policies-title">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">
          Scheduling governance
        </p>
        <h1
          id="scheduling-policies-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Policy profiles
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Configure hard consecutive-period limits and weighted optimization preferences. One
          profile is assigned to each academic term.
        </p>
      </div>
      <BaseButton v-if="canManage" @click="openCreate"
        ><Plus :size="17" />Add policy profile</BaseButton
      >
    </div>

    <AppAlert
      v-if="activateMutation.error.value || archiveMutation.error.value"
      tone="danger"
      class="mt-6"
    >
      {{ activateMutation.error.value?.message ?? archiveMutation.error.value?.message }}
    </AppAlert>

    <div class="mt-8">
      <div
        v-if="policiesQuery.isLoading.value"
        class="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
      >
        Loading scheduling policies…
      </div>
      <AppAlert v-else-if="policiesQuery.error.value" tone="danger">
        {{ policiesQuery.error.value.message }}
      </AppAlert>
      <DataTable
        v-else-if="policiesQuery.data.value?.length"
        caption="Scheduling policy profiles"
        :columns="policyColumns"
        :total-label="`${policiesQuery.data.value.length} policy profile${policiesQuery.data.value.length === 1 ? '' : 's'}`"
      >
        <tr v-for="policy in policiesQuery.data.value" :key="policy.uuid">
          <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">{{ policy.name }}</td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ presetLabel(policy.optimization_preset) }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ policy.max_consecutive_periods }} periods
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            Teacher {{ policy.minimize_teacher_gaps_weight }} · Section
            {{ policy.minimize_section_gaps_weight }} · Preferred
            {{ policy.preferred_periods_weight }}
          </td>
          <td class="px-5 py-4">
            <StatusBadge :tone="policy.is_term_active ? 'success' : 'neutral'">
              {{ policy.is_term_active ? 'Active term policy' : 'Inactive' }}
            </StatusBadge>
          </td>
          <td v-if="canManage" class="px-5 py-4 text-right">
            <TableActionMenu :label="`Actions for ${policy.name}`">
              <TableActionMenuItem
                v-if="!policy.is_term_active"
                label="Use for active term"
                :icon="CheckCircle2"
                :disabled="activateMutation.isPending.value"
                @select="activateMutation.mutate(policy)"
              />
              <TableActionMenuItem label="Edit" :icon="Pencil" @select="openEdit(policy)" />
              <TableActionMenuItem
                v-if="!policy.is_term_active"
                label="Archive"
                :icon="Archive"
                tone="danger"
                @select="confirmArchive(policy)"
              />
            </TableActionMenu>
          </td>
        </tr>
      </DataTable>
      <EmptyState
        v-else
        title="No scheduling policy profiles"
        description="Create a verified local policy profile, then assign it to the active academic term."
      />
    </div>

    <FormDrawer
      :open="drawerOpen"
      :title="editing ? 'Edit policy profile' : 'Add policy profile'"
      description="Weights range from 0 (ignored) to 100 (highest optimization priority). Hard collision constraints always remain enabled."
      :close-disabled="isSubmitting"
      @close="closeDrawer"
    >
      <form class="space-y-5" @submit="onSubmit">
        <fieldset :disabled="isSubmitting" class="space-y-5 disabled:opacity-60">
          <label class="block"
            ><span class="form-label">Profile name</span
            ><input
              v-model="name"
              class="form-input"
              :aria-invalid="Boolean(errors.name)"
              placeholder="Balanced SY 2026–2027"
            /><span v-if="errors.name" class="form-error">{{ errors.name }}</span></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label class="block"
              ><span class="form-label">Optimization preset</span
              ><select
                v-model="optimizationPreset"
                class="form-input"
                :aria-invalid="Boolean(errors.optimization_preset)"
                @change="applyPreset"
              >
                <option value="balanced">Balanced</option>
                <option value="teacher_friendly">Teacher-friendly</option>
                <option value="section_friendly">Section-friendly</option>
                <option value="room_efficient">Room-efficient</option>
                <option value="minimal_changes">Minimal changes</option>
                <option value="custom">Custom</option></select
              ><span v-if="errors.optimization_preset" class="form-error">{{
                errors.optimization_preset
              }}</span></label
            >
            <label class="block"
              ><span class="form-label">Maximum consecutive periods</span
              ><input
                v-model="maxConsecutivePeriods"
                type="number"
                min="1"
                max="12"
                class="form-input"
                :aria-invalid="Boolean(errors.max_consecutive_periods)"
              /><span v-if="errors.max_consecutive_periods" class="form-error">{{
                errors.max_consecutive_periods
              }}</span></label
            >
          </div>
          <div class="form-control-frame rounded-xl border p-4">
            <div class="mb-4 flex items-center gap-2">
              <SlidersHorizontal :size="18" class="text-brand-700 dark:text-brand-300" />
              <h3 class="font-extrabold text-slate-900 dark:text-white">Preference weights</h3>
            </div>
            <div class="space-y-4">
              <label
                v-for="definition in weightDefinitions"
                :key="definition.key"
                class="grid gap-2 sm:grid-cols-[1fr_96px] sm:items-center"
              >
                <span
                  ><span class="block text-sm font-normal text-slate-800 dark:text-slate-100">{{
                    definition.label
                  }}</span
                  ><span class="block text-xs leading-5 text-slate-500">{{
                    definition.help
                  }}</span></span
                >
                <input
                  v-model="weightFields[definition.key].value"
                  type="number"
                  min="0"
                  max="100"
                  class="form-input !mt-0"
                  :aria-invalid="Boolean(errors[definition.key])"
                />
                <span v-if="errors[definition.key]" class="form-error sm:col-span-2">{{
                  errors[definition.key]
                }}</span>
              </label>
            </div>
          </div>
        </fieldset>
        <div
          v-if="submissionError"
          class="rounded-xl bg-red-50 p-4 text-sm text-red-700"
          role="alert"
        >
          {{ submissionError }}
        </div>
        <div class="form-drawer-actions border-t border-slate-200 pt-5 dark:border-slate-700">
          <BaseButton
            type="button"
            variant="secondary"
            :disabled="isSubmitting"
            @click="closeDrawer"
            >Cancel</BaseButton
          ><BaseButton type="submit" :disabled="isSubmitting">{{
            isSubmitting ? (editing ? 'Updating…' : 'Saving…') : editing ? 'Update' : 'Save'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>
  </section>
</template>
