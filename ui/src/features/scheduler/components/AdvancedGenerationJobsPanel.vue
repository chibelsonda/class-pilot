<script setup lang="ts">
import { computed, ref } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  BrainCircuit,
  CalendarClock,
  ChevronLeft,
  ChevronRight,
  Eye,
  LoaderCircle,
} from 'lucide-vue-next';
import { getSchoolSubscription } from '@/features/subscriptions/services/subscriptionsService';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useToast } from '@/shared/composables/useToast';
import { isAdvancedSolverAvailable } from '@/shared/lib/env';
import type { UUID } from '@/shared/schemas/identifiers';
import type { ScheduleGenerationJobApiRow, ScheduleVersionApiRow } from '@/shared/types/database';
import { formatMinuteOfDay } from '@/shared/utils/time';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { generationSettingsSchema, type GenerationSettings } from '../schemas/generation';
import { finalizeGenerationJobSchema } from '../schemas/generationJob';
import {
  cancelGenerationJob,
  enqueueGenerationJob,
  finalizeGenerationJob,
  getGenerationJobPreview,
  listGenerationJobs,
} from '../services/generationJobsService';
import { getScheduleEntries } from '../services/scheduleService';

const jobColumns = [
  { key: 'status', label: 'Status' },
  { key: 'requested', label: 'Requested' },
  { key: 'scope', label: 'Scope' },
  { key: 'attempts', label: 'Attempts' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;

const props = defineProps<{
  schoolUuid: UUID | null;
  academicTermUuid: UUID | null;
  canGenerate: boolean;
  readinessBlocked: boolean;
  versions: ScheduleVersionApiRow[];
  versionsLoading: boolean;
}>();

const queryClient = useQueryClient();
const toast = useToast();
const queueDrawerOpen = ref(false);
const reviewDrawerOpen = ref(false);
const selectedJobUuid = ref<UUID | null>(null);
const previewPage = ref(1);
const actionError = ref<string | null>(null);
const isCancelling = ref(false);

const hasContext = computed(() => Boolean(props.schoolUuid && props.academicTermUuid));
const queryEnabled = computed(
  () => isAdvancedSolverAvailable && hasContext.value && props.canGenerate,
);

const subscriptionQuery = useQuery({
  queryKey: computed(() => ['school-subscription', props.schoolUuid]),
  queryFn: () => {
    if (!props.schoolUuid) throw new Error('Select a school before checking solver access.');
    return getSchoolSubscription(props.schoolUuid);
  },
  enabled: queryEnabled,
});

const jobsQuery = useQuery({
  queryKey: computed(() => ['schedule-generation-jobs', props.schoolUuid, props.academicTermUuid]),
  queryFn: () => {
    if (!props.schoolUuid || !props.academicTermUuid) {
      throw new Error('Select a school and academic term before loading generation jobs.');
    }
    return listGenerationJobs(props.schoolUuid, props.academicTermUuid);
  },
  enabled: queryEnabled,
  refetchInterval: 5000,
});

const hasEntitlement = computed(
  () => subscriptionQuery.data.value?.entitlements.advanced_solver?.enabled === true,
);
const activeJob = computed(() =>
  (jobsQuery.data.value ?? []).find((job) =>
    ['queued', 'leased', 'result_ready'].includes(job.status),
  ),
);
const selectedJob = computed(
  () => (jobsQuery.data.value ?? []).find((job) => job.job_uuid === selectedJobUuid.value) ?? null,
);
const canQueue = computed(
  () =>
    queryEnabled.value &&
    hasEntitlement.value &&
    subscriptionQuery.data.value?.is_writable === true &&
    !props.readinessBlocked &&
    !activeJob.value,
);

const initialSettings: GenerationSettings = {
  seed: 2026,
  time_limit_ms: 300000,
  base_schedule_version_uuid: null,
  regeneration_scope: 'full',
  scope_resource_uuid: null,
};

const queueForm = useForm({
  validationSchema: toTypedSchema(generationSettingsSchema),
  initialValues: initialSettings,
});
const [seed] = queueForm.defineField('seed');
const [timeLimit] = queueForm.defineField('time_limit_ms');
const [baseVersionUuid] = queueForm.defineField('base_schedule_version_uuid');
const [regenerationScope] = queueForm.defineField('regeneration_scope');
const [scopeResourceUuid] = queueForm.defineField('scope_resource_uuid');

const baselineEntriesQuery = useQuery({
  queryKey: computed(() => [
    'schedule-entries',
    props.schoolUuid,
    baseVersionUuid.value,
    'advanced-generation-baseline',
  ]),
  queryFn: () => {
    if (!props.schoolUuid || !baseVersionUuid.value) {
      throw new Error('Select a starting version before loading scope resources.');
    }
    return getScheduleEntries(props.schoolUuid, baseVersionUuid.value);
  },
  enabled: computed(() =>
    Boolean(queueDrawerOpen.value && props.schoolUuid && baseVersionUuid.value),
  ),
});

const scopeResourceOptions = computed(() => {
  const unique = new Map<UUID, string>();
  for (const entry of baselineEntriesQuery.data.value ?? []) {
    if (regenerationScope.value === 'teacher') {
      unique.set(entry.teacher_uuid, entry.teacher_name);
    } else if (regenerationScope.value === 'section') {
      unique.set(entry.target_uuid, entry.target_name);
    }
  }
  return [...unique]
    .map(([uuid, name]) => ({ uuid, name }))
    .sort((left, right) => left.name.localeCompare(right.name));
});

const finalizeForm = useForm({
  validationSchema: toTypedSchema(finalizeGenerationJobSchema),
  initialValues: { confirm: false },
});
const [finalizeConfirmed] = finalizeForm.defineField('confirm');

const previewQuery = useQuery({
  queryKey: computed(() => [
    'schedule-generation-job-preview',
    props.schoolUuid,
    selectedJobUuid.value,
    previewPage.value,
  ]),
  queryFn: () => {
    if (!props.schoolUuid || !selectedJobUuid.value) {
      throw new Error('Select a generation job before loading its preview.');
    }
    return getGenerationJobPreview(props.schoolUuid, selectedJobUuid.value, previewPage.value);
  },
  enabled: computed(() => reviewDrawerOpen.value && selectedJob.value?.status === 'result_ready'),
});

const previewTotal = computed(() => previewQuery.data.value?.[0]?.total_count ?? 0);
const previewPageCount = computed(() => Math.max(1, Math.ceil(previewTotal.value / 50)));

function statusTone(
  status: ScheduleGenerationJobApiRow['status'],
): 'neutral' | 'success' | 'warning' | 'danger' | 'info' {
  if (status === 'completed') return 'success';
  if (status === 'queued' || status === 'leased') return 'info';
  if (status === 'result_ready') return 'warning';
  if (status === 'infeasible' || status === 'timed_out') return 'warning';
  if (status === 'failed') return 'danger';
  return 'neutral';
}

function statusLabel(status: ScheduleGenerationJobApiRow['status']): string {
  const labels: Record<ScheduleGenerationJobApiRow['status'], string> = {
    queued: 'Queued',
    leased: 'Solving',
    result_ready: 'Result ready',
    completed: 'Draft saved',
    infeasible: 'Infeasible',
    timed_out: 'Timed out',
    cancelled: 'Cancelled',
    failed: 'Failed',
  };
  return labels[status];
}

function scopeLabel(scope: GenerationSettings['regeneration_scope']): string {
  if (scope === 'teacher') return 'One teacher';
  if (scope === 'section') return 'One class or learning group';
  return 'Full schedule';
}

function formatDateTime(value: string | null): string {
  if (!value) return 'Not recorded';
  return new Intl.DateTimeFormat('en-PH', {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(new Date(value));
}

function formatDuration(milliseconds: number | undefined): string {
  if (milliseconds === undefined) return 'Not reported';
  if (milliseconds < 1000) return `${milliseconds} ms`;
  return `${(milliseconds / 1000).toFixed(1)} s`;
}

function openQueueDrawer(): void {
  queueForm.resetForm({ values: initialSettings });
  actionError.value = null;
  queueDrawerOpen.value = true;
}

function handleBaseVersionChange(): void {
  if (!baseVersionUuid.value) queueForm.setFieldValue('regeneration_scope', 'full');
  queueForm.setFieldValue('scope_resource_uuid', null);
}

function handleScopeChange(): void {
  queueForm.setFieldValue('scope_resource_uuid', null);
}

const submitQueue = queueForm.handleSubmit(async (values) => {
  if (!props.schoolUuid || !props.academicTermUuid || !canQueue.value) return;
  actionError.value = null;
  try {
    const job = await enqueueGenerationJob(props.schoolUuid, props.academicTermUuid, values);
    await queryClient.invalidateQueries({
      queryKey: ['schedule-generation-jobs', props.schoolUuid, props.academicTermUuid],
    });
    queueDrawerOpen.value = false;
    toast.success(`Advanced solver job ${job.status === 'queued' ? 'queued' : 'restored'}.`);
  } catch (error) {
    actionError.value =
      error instanceof Error ? error.message : 'The generation job was not queued.';
  }
});

function openReviewDrawer(job: ScheduleGenerationJobApiRow): void {
  selectedJobUuid.value = job.job_uuid;
  previewPage.value = 1;
  actionError.value = null;
  finalizeForm.resetForm({ values: { confirm: false } });
  reviewDrawerOpen.value = true;
}

async function cancelSelectedJob(): Promise<void> {
  if (!props.schoolUuid || !selectedJob.value) return;
  isCancelling.value = true;
  actionError.value = null;
  try {
    await cancelGenerationJob(props.schoolUuid, selectedJob.value.job_uuid);
    await queryClient.invalidateQueries({
      queryKey: ['schedule-generation-jobs', props.schoolUuid, props.academicTermUuid],
    });
    toast.success(
      selectedJob.value.status === 'leased'
        ? 'Cancellation requested from the worker.'
        : 'Generation job cancelled.',
    );
  } catch (error) {
    actionError.value = error instanceof Error ? error.message : 'The job could not be cancelled.';
  } finally {
    isCancelling.value = false;
  }
}

const submitFinalize = finalizeForm.handleSubmit(async () => {
  if (!props.schoolUuid || !selectedJob.value || selectedJob.value.status !== 'result_ready')
    return;
  actionError.value = null;
  try {
    const saved = await finalizeGenerationJob(props.schoolUuid, selectedJob.value.job_uuid);
    await Promise.all([
      queryClient.invalidateQueries({
        queryKey: ['schedule-generation-jobs', props.schoolUuid, props.academicTermUuid],
      }),
      queryClient.invalidateQueries({ queryKey: ['schedule-versions', props.schoolUuid] }),
    ]);
    reviewDrawerOpen.value = false;
    toast.success(`Draft schedule v${saved.version_number} saved after server validation.`);
  } catch (error) {
    actionError.value = error instanceof Error ? error.message : 'The staged result was not saved.';
  }
});

const days = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
</script>

<template>
  <section
    aria-labelledby="advanced-solver-title"
    class="mt-6 rounded-xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
  >
    <div class="flex flex-col justify-between gap-4 lg:flex-row lg:items-start">
      <div class="max-w-3xl">
        <div class="flex flex-wrap items-center gap-2">
          <h2 id="advanced-solver-title" class="text-lg font-bold text-slate-950 dark:text-white">
            Advanced solver jobs
          </h2>
          <StatusBadge :tone="isAdvancedSolverAvailable ? 'info' : 'neutral'">
            {{ isAdvancedSolverAvailable ? 'Service configured' : 'Worker not deployed' }}
          </StatusBadge>
        </div>
        <p class="mt-2 text-sm leading-6 text-slate-600 dark:text-slate-400">
          Queue a tenant-authorized CP-SAT run, monitor its truthful state, review a staged
          placement preview, then explicitly save it as a new draft after server validation.
        </p>
      </div>
      <BaseButton :disabled="!canQueue" @click="openQueueDrawer">
        <BrainCircuit :size="17" />Queue advanced run
      </BaseButton>
    </div>

    <AppAlert v-if="!isAdvancedSolverAvailable" tone="warning" class="mt-5">
      Advanced generation is disabled in this deployment. Set the documented public availability
      flag only after migration 023 and the authenticated worker service are deployed and monitored.
    </AppAlert>
    <AppAlert v-else-if="!canGenerate" tone="danger" class="mt-5">
      Your school role does not allow schedule generation.
    </AppAlert>
    <AppAlert v-else-if="subscriptionQuery.error.value" tone="danger" class="mt-5">
      {{ subscriptionQuery.error.value.message }}
    </AppAlert>
    <AppAlert
      v-else-if="!subscriptionQuery.isLoading.value && !hasEntitlement"
      tone="warning"
      class="mt-5"
    >
      The active school plan does not include the advanced solver.
    </AppAlert>
    <AppAlert v-else-if="readinessBlocked" tone="warning" class="mt-5">
      Resolve every readiness error before queuing an advanced run.
    </AppAlert>
    <AppAlert v-else-if="activeJob" tone="info" class="mt-5">
      This term already has an active job. Open it below to monitor, cancel, or review the result.
    </AppAlert>
    <AppAlert v-if="jobsQuery.error.value" tone="danger" class="mt-5">
      {{ jobsQuery.error.value.message }}
    </AppAlert>

    <div
      v-if="jobsQuery.isLoading.value"
      class="mt-6 flex items-center gap-2 text-sm text-slate-500"
      role="status"
    >
      <LoaderCircle :size="17" class="animate-spin" />Loading generation jobs…
    </div>
    <DataTable
      v-else-if="jobsQuery.data.value?.length"
      class="mt-6"
      caption="Advanced generation jobs"
      :columns="jobColumns"
      embedded
    >
      <tr v-for="job in jobsQuery.data.value" :key="job.job_uuid">
        <td class="whitespace-nowrap px-5 py-4">
          <StatusBadge :tone="statusTone(job.status)">{{ statusLabel(job.status) }}</StatusBadge>
          <span
            v-if="job.cancel_requested_at && job.status === 'leased'"
            class="ml-2 text-xs text-slate-600 dark:text-slate-300"
          >
            cancellation requested
          </span>
        </td>
        <td class="whitespace-nowrap px-5 py-4 text-slate-700 dark:text-slate-300">
          {{ formatDateTime(job.requested_at) }}
        </td>
        <td class="px-5 py-4 text-slate-700 dark:text-slate-300">
          {{ scopeLabel(job.regeneration_scope) }}
        </td>
        <td class="px-5 py-4 text-slate-700 dark:text-slate-300">{{ job.attempt_count }}</td>
        <td class="whitespace-nowrap px-5 py-4 text-right">
          <TableActionMenu :label="`Actions for ${statusLabel(job.status)} job`">
            <TableActionMenuItem
              :label="job.status === 'result_ready' ? 'Review result' : 'View details'"
              :icon="Eye"
              @select="openReviewDrawer(job)"
            />
          </TableActionMenu>
        </td>
      </tr>
    </DataTable>
    <p v-else-if="isAdvancedSolverAvailable && queryEnabled" class="mt-6 text-sm text-slate-500">
      No advanced solver jobs have been requested for this term.
    </p>

    <FormDrawer
      :open="queueDrawerOpen"
      title="Queue advanced solver run"
      description="The immutable UUID-only snapshot is created by the authorized database function."
      :close-disabled="queueForm.isSubmitting.value"
      @close="queueDrawerOpen = false"
    >
      <form id="advanced-generation-form" class="space-y-5" @submit="submitQueue">
        <div>
          <label
            for="advanced-base-version"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
          >
            Starting schedule version
          </label>
          <select
            id="advanced-base-version"
            v-model="baseVersionUuid"
            :disabled="versionsLoading"
            :aria-invalid="Boolean(queueForm.errors.value.base_schedule_version_uuid)"
            :aria-describedby="
              queueForm.errors.value.base_schedule_version_uuid
                ? 'advanced-base-version-error'
                : 'advanced-base-version-help'
            "
            :class="
              queueForm.errors.value.base_schedule_version_uuid
                ? 'border-red-500 ring-1 ring-red-500'
                : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
            @change="handleBaseVersionChange"
          >
            <option :value="null">No baseline — generate from scratch</option>
            <option
              v-for="version in versions"
              :key="version.version_uuid"
              :value="version.version_uuid"
            >
              Version {{ version.version_number }} · {{ version.status.replaceAll('_', ' ') }} ·
              {{ version.entry_count }} meetings
            </option>
          </select>
          <p
            v-if="queueForm.errors.value.base_schedule_version_uuid"
            id="advanced-base-version-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ queueForm.errors.value.base_schedule_version_uuid }}
          </p>
          <p v-else id="advanced-base-version-help" class="mt-1.5 text-xs leading-5 text-slate-500">
            Select a baseline to preserve locked placements or regenerate one resource.
          </p>
        </div>

        <div>
          <label
            for="advanced-generation-scope"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
          >
            Regeneration scope
          </label>
          <select
            id="advanced-generation-scope"
            v-model="regenerationScope"
            :disabled="!baseVersionUuid"
            :aria-invalid="Boolean(queueForm.errors.value.regeneration_scope)"
            :aria-describedby="
              queueForm.errors.value.regeneration_scope
                ? 'advanced-generation-scope-error'
                : undefined
            "
            :class="
              queueForm.errors.value.regeneration_scope
                ? 'border-red-500 ring-1 ring-red-500'
                : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 disabled:bg-slate-100 dark:bg-slate-900 dark:text-white"
            @change="handleScopeChange"
          >
            <option value="full">Full schedule</option>
            <option value="teacher">One teacher</option>
            <option value="section">One class or learning group</option>
          </select>
          <p
            v-if="queueForm.errors.value.regeneration_scope"
            id="advanced-generation-scope-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ queueForm.errors.value.regeneration_scope }}
          </p>
        </div>

        <div v-if="regenerationScope !== 'full'">
          <label
            for="advanced-scope-resource"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
          >
            {{ regenerationScope === 'teacher' ? 'Teacher' : 'Class or learning group' }}
          </label>
          <select
            id="advanced-scope-resource"
            v-model="scopeResourceUuid"
            :disabled="baselineEntriesQuery.isLoading.value"
            :aria-invalid="Boolean(queueForm.errors.value.scope_resource_uuid)"
            :aria-describedby="
              queueForm.errors.value.scope_resource_uuid
                ? 'advanced-scope-resource-error'
                : undefined
            "
            :class="
              queueForm.errors.value.scope_resource_uuid
                ? 'border-red-500 ring-1 ring-red-500'
                : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 disabled:bg-slate-100 dark:bg-slate-900 dark:text-white"
          >
            <option :value="null">Select a resource</option>
            <option
              v-for="resource in scopeResourceOptions"
              :key="resource.uuid"
              :value="resource.uuid"
            >
              {{ resource.name }}
            </option>
          </select>
          <p
            v-if="queueForm.errors.value.scope_resource_uuid"
            id="advanced-scope-resource-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ queueForm.errors.value.scope_resource_uuid }}
          </p>
        </div>

        <AppAlert v-if="baselineEntriesQuery.error.value" tone="danger">
          {{ baselineEntriesQuery.error.value.message }}
        </AppAlert>

        <div>
          <label
            for="advanced-generation-seed"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
          >
            Deterministic seed
          </label>
          <input
            id="advanced-generation-seed"
            v-model="seed"
            type="number"
            :aria-invalid="Boolean(queueForm.errors.value.seed)"
            :aria-describedby="
              queueForm.errors.value.seed ? 'advanced-generation-seed-error' : undefined
            "
            :class="
              queueForm.errors.value.seed
                ? 'border-red-500 ring-1 ring-red-500'
                : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
          />
          <p
            v-if="queueForm.errors.value.seed"
            id="advanced-generation-seed-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ queueForm.errors.value.seed }}
          </p>
        </div>

        <div>
          <label
            for="advanced-generation-time-limit"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
          >
            Time limit (milliseconds)
          </label>
          <input
            id="advanced-generation-time-limit"
            v-model="timeLimit"
            type="number"
            step="1000"
            :aria-invalid="Boolean(queueForm.errors.value.time_limit_ms)"
            :aria-describedby="
              queueForm.errors.value.time_limit_ms
                ? 'advanced-generation-time-limit-error'
                : 'advanced-generation-time-limit-help'
            "
            :class="
              queueForm.errors.value.time_limit_ms
                ? 'border-red-500 ring-1 ring-red-500'
                : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
          />
          <p
            v-if="queueForm.errors.value.time_limit_ms"
            id="advanced-generation-time-limit-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ queueForm.errors.value.time_limit_ms }}
          </p>
          <p
            v-else
            id="advanced-generation-time-limit-help"
            class="mt-1.5 text-xs leading-5 text-slate-500"
          >
            A timeout is reported separately from infeasibility and never saves a partial result.
          </p>
        </div>

        <AppAlert v-if="actionError" tone="danger">{{ actionError }}</AppAlert>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="queueForm.isSubmitting.value"
            @click="queueDrawerOpen = false"
            >Cancel</BaseButton
          >
          <BaseButton
            type="submit"
            form="advanced-generation-form"
            :disabled="queueForm.isSubmitting.value"
          >
            <LoaderCircle v-if="queueForm.isSubmitting.value" :size="16" class="animate-spin" />
            {{ queueForm.isSubmitting.value ? 'Queuing…' : 'Queue run' }}
          </BaseButton>
        </div>
      </template>
    </FormDrawer>

    <FormDrawer
      :open="reviewDrawerOpen"
      :title="
        selectedJob?.status === 'result_ready' ? 'Review staged result' : 'Generation job details'
      "
      description="Only public UUID contracts cross the browser boundary."
      :close-disabled="finalizeForm.isSubmitting.value || isCancelling"
      @close="reviewDrawerOpen = false"
    >
      <div v-if="selectedJob" class="space-y-6">
        <div class="flex items-center justify-between gap-3">
          <StatusBadge :tone="statusTone(selectedJob.status)">{{
            statusLabel(selectedJob.status)
          }}</StatusBadge>
          <span class="font-mono text-xs text-slate-500"
            >Job …{{ selectedJob.job_uuid.slice(-8) }}</span
          >
        </div>

        <dl class="grid grid-cols-2 gap-4 rounded-lg bg-slate-50 p-4 text-sm dark:bg-slate-900">
          <div>
            <dt class="text-xs font-normal text-slate-500">Requested</dt>
            <dd class="mt-1 font-semibold text-slate-900 dark:text-white">
              {{ formatDateTime(selectedJob.requested_at) }}
            </dd>
          </div>
          <div>
            <dt class="text-xs font-normal text-slate-500">Scope</dt>
            <dd class="mt-1 font-semibold text-slate-900 dark:text-white">
              {{ scopeLabel(selectedJob.regeneration_scope) }}
            </dd>
          </div>
          <div>
            <dt class="text-xs font-normal text-slate-500">Elapsed</dt>
            <dd class="mt-1 font-semibold text-slate-900 dark:text-white">
              {{ formatDuration(selectedJob.result_metrics.elapsed_ms) }}
            </dd>
          </div>
          <div>
            <dt class="text-xs font-normal text-slate-500">Search branches</dt>
            <dd class="mt-1 font-semibold text-slate-900 dark:text-white">
              {{ selectedJob.result_metrics.explored_nodes ?? 'Not reported' }}
            </dd>
          </div>
          <div>
            <dt class="text-xs font-normal text-slate-500">Objective value</dt>
            <dd class="mt-1 font-semibold text-slate-900 dark:text-white">
              {{ selectedJob.result_metrics.objective_value ?? 'Not reported' }}
            </dd>
          </div>
          <div>
            <dt class="text-xs font-normal text-slate-500">Attempts</dt>
            <dd class="mt-1 font-semibold text-slate-900 dark:text-white">
              {{ selectedJob.attempt_count }}
            </dd>
          </div>
        </dl>

        <AppAlert v-if="selectedJob.status === 'timed_out'" tone="warning">
          The solver reached its time limit. This does not prove that the scheduling problem is
          infeasible.
        </AppAlert>
        <AppAlert v-else-if="selectedJob.status === 'infeasible'" tone="warning">
          The solver proved that no complete result satisfies the modeled hard constraints.
        </AppAlert>
        <AppAlert v-else-if="selectedJob.status === 'failed'" tone="danger">
          The worker stopped with code {{ selectedJob.failure_code ?? 'unknown_failure' }}. No draft
          was created.
        </AppAlert>

        <div v-if="selectedJob.status === 'result_ready'">
          <div class="mb-3 flex items-center justify-between gap-3">
            <div>
              <h3 class="font-bold text-slate-950 dark:text-white">Staged placements</h3>
              <p class="mt-1 text-xs text-slate-500">
                {{ previewTotal }} complete meeting placements
              </p>
            </div>
            <StatusBadge tone="warning">Not saved</StatusBadge>
          </div>
          <div
            v-if="previewQuery.isLoading.value"
            class="flex items-center gap-2 py-8 text-sm text-slate-500"
            role="status"
          >
            <LoaderCircle :size="17" class="animate-spin" />Loading staged placements…
          </div>
          <AppAlert v-else-if="previewQuery.error.value" tone="danger">
            {{ previewQuery.error.value.message }}
          </AppAlert>
          <div v-else class="space-y-2">
            <article
              v-for="entry in previewQuery.data.value ?? []"
              :key="`${entry.assignment_uuid}-${entry.meeting_index}`"
              class="rounded-lg border border-slate-200 p-3 dark:border-slate-800"
            >
              <div class="flex items-start justify-between gap-3">
                <div>
                  <p class="text-sm font-bold text-slate-950 dark:text-white">
                    {{ entry.subject_code }} · {{ entry.target_name }}
                  </p>
                  <p class="mt-1 text-xs leading-5 text-slate-500">
                    {{ entry.teacher_name }} · {{ entry.room_name }}
                  </p>
                </div>
                <CalendarClock :size="17" class="shrink-0 text-brand-700 dark:text-brand-400" />
              </div>
              <p class="mt-2 text-xs font-semibold text-slate-700 dark:text-slate-300">
                {{ days[entry.day_of_week - 1] }} ·
                {{ formatMinuteOfDay(entry.starts_at_minute) }}–{{
                  formatMinuteOfDay(entry.ends_at_minute)
                }}
              </p>
            </article>
          </div>
          <div v-if="previewPageCount > 1" class="mt-4 flex items-center justify-between gap-3">
            <BaseButton
              variant="secondary"
              size="sm"
              :disabled="previewPage === 1"
              @click="previewPage -= 1"
            >
              <ChevronLeft :size="15" />Previous
            </BaseButton>
            <span class="text-xs font-semibold text-slate-500"
              >Page {{ previewPage }} of {{ previewPageCount }}</span
            >
            <BaseButton
              variant="secondary"
              size="sm"
              :disabled="previewPage === previewPageCount"
              @click="previewPage += 1"
            >
              Next<ChevronRight :size="15" />
            </BaseButton>
          </div>

          <form
            id="finalize-generation-job-form"
            class="mt-6 border-t border-slate-200 pt-5 dark:border-slate-800"
            @submit="submitFinalize"
          >
            <label class="flex items-start gap-3 text-sm text-slate-700 dark:text-slate-300">
              <input
                v-model="finalizeConfirmed"
                type="checkbox"
                :class="
                  finalizeForm.errors.value.confirm
                    ? 'border-red-500 ring-1 ring-red-500'
                    : 'border-slate-300'
                "
                class="mt-0.5 h-4 w-4 rounded text-brand-600 focus:ring-brand-600"
                :aria-invalid="Boolean(finalizeForm.errors.value.confirm)"
                :aria-describedby="
                  finalizeForm.errors.value.confirm
                    ? 'finalize-generation-confirm-error'
                    : 'finalize-generation-confirm-help'
                "
              />
              <span
                >I reviewed this staged result and want to validate and save it as a new
                draft.</span
              >
            </label>
            <p
              v-if="finalizeForm.errors.value.confirm"
              id="finalize-generation-confirm-error"
              class="mt-2 text-sm text-red-600"
            >
              {{ finalizeForm.errors.value.confirm }}
            </p>
            <p
              v-else
              id="finalize-generation-confirm-help"
              class="mt-2 text-xs leading-5 text-slate-500"
            >
              Finalization re-resolves tenant-owned resources and every hard constraint
              transactionally. Published schedules are never modified.
            </p>
          </form>
        </div>

        <AppAlert v-if="actionError" tone="danger">{{ actionError }}</AppAlert>
      </div>
      <template #footer>
        <div v-if="selectedJob" class="flex flex-wrap justify-end gap-3">
          <BaseButton
            v-if="['queued', 'leased', 'result_ready'].includes(selectedJob.status)"
            variant="danger"
            :disabled="isCancelling || finalizeForm.isSubmitting.value"
            @click="cancelSelectedJob"
          >
            {{
              isCancelling
                ? 'Cancelling…'
                : selectedJob.status === 'leased'
                  ? 'Request cancellation'
                  : 'Cancel job'
            }}
          </BaseButton>
          <BaseButton
            variant="secondary"
            :disabled="isCancelling || finalizeForm.isSubmitting.value"
            @click="reviewDrawerOpen = false"
            >Close</BaseButton
          >
          <BaseButton
            v-if="selectedJob.status === 'result_ready'"
            type="submit"
            form="finalize-generation-job-form"
            :disabled="
              isCancelling ||
              finalizeForm.isSubmitting.value ||
              previewQuery.isLoading.value ||
              Boolean(previewQuery.error.value)
            "
          >
            <LoaderCircle v-if="finalizeForm.isSubmitting.value" :size="16" class="animate-spin" />
            {{ finalizeForm.isSubmitting.value ? 'Saving draft…' : 'Validate and save draft' }}
          </BaseButton>
        </div>
      </template>
    </FormDrawer>
  </section>
</template>
