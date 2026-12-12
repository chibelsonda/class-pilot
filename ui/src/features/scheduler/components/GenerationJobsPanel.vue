<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useRouter } from 'vue-router';
import { useForm } from 'vee-validate';
import { LoaderCircle } from 'lucide-vue-next';
import { getSchoolSubscription } from '@/features/subscriptions/services/subscriptionsService';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import {
  isBackendGenerationJobsEnabled,
  isBackendSchedulesEnabled,
  isBackendSubscriptionsEnabled,
  isServerGenerationAvailable,
} from '@/shared/lib/env';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { generationSettingsSchema, type GenerationSettings } from '../schemas/generation';
import type { BackendSchedulingJob } from '../schemas/backendGenerationJobs';
import GenerationRunDetails from './GenerationRunDetails.vue';
import {
  cancelGenerationJob,
  enqueueGenerationJob,
  finalizeGenerationJob,
  listGenerationJobs,
} from '../services/generationJobsApi';
import { getScheduleEntries, listScheduleVersions } from '../services/scheduleApi';

const props = defineProps<{
  schoolUuid: string;
  academicTermUuid: string;
  canGenerate: boolean;
  ready: boolean;
}>();
const router = useRouter();
const queryClient = useQueryClient();
const settingsOpen = ref(false);
const actionError = ref('');
const pendingAction = ref<'queue' | 'open' | 'cancel' | null>(null);
const pending = computed(() => pendingAction.value !== null);
let active = true;
onBeforeUnmount(() => {
  active = false;
});
let pendingRequest: { settings: string; key: string } | undefined;
const deploymentReady =
  isServerGenerationAvailable && isBackendGenerationJobsEnabled && isBackendSchedulesEnabled;
const available = computed(() => deploymentReady && props.canGenerate);
const jobsKey = computed(() => [
  'schedule-generation-jobs',
  props.schoolUuid,
  props.academicTermUuid,
]);
const jobs = useQuery({
  queryKey: jobsKey,
  queryFn: () => listGenerationJobs(props.schoolUuid, props.academicTermUuid),
  enabled: available,
  refetchInterval: (query) =>
    query.state.data?.some((job) => job.status === 'queued' || job.status === 'leased')
      ? 3_000
      : false,
});
const activeJob = computed(() =>
  jobs.data.value?.find((job) => ['queued', 'leased', 'result_ready'].includes(job.status)),
);
const displayedJob = computed(
  () => activeJob.value ?? (pendingAction.value === 'queue' ? undefined : jobs.data.value?.[0]),
);
const jobHistory = computed(() =>
  (jobs.data.value ?? [])
    .filter((job) => job.job_uuid !== displayedJob.value?.job_uuid)
    .slice(0, 10),
);
const canQueue = computed(
  () =>
    available.value && props.ready && jobs.isSuccess.value && !activeJob.value && !pending.value,
);
const subscription = useQuery({
  queryKey: computed(() => ['school-subscription', props.schoolUuid]),
  queryFn: () => getSchoolSubscription(props.schoolUuid),
  enabled: computed(() => available.value && isBackendSubscriptionsEnabled),
});
const hasAdvanced = computed(
  () =>
    subscription.data.value?.is_writable === true &&
    subscription.data.value.entitlements.advanced_solver?.enabled === true,
);
const versions = useQuery({
  queryKey: computed(() => ['schedule-versions', props.schoolUuid, props.academicTermUuid]),
  queryFn: () => listScheduleVersions(props.schoolUuid, props.academicTermUuid),
  enabled: computed(() => settingsOpen.value && hasAdvanced.value),
});
const standardSettings: GenerationSettings = {
  seed: 2026,
  time_limit_ms: 30_000,
  base_schedule_version_uuid: null,
  regeneration_scope: 'full',
  scope_resource_uuid: null,
};
const form = useForm({
  validationSchema: toTypedSchema(generationSettingsSchema),
  initialValues: { ...standardSettings, time_limit_ms: 300_000 },
});
const [seed] = form.defineField('seed');
const [timeLimit] = form.defineField('time_limit_ms');
const [baseline] = form.defineField('base_schedule_version_uuid');
const [scope] = form.defineField('regeneration_scope');
const [resource] = form.defineField('scope_resource_uuid');
const { errors, isSubmitting } = form;
const baselineEntries = useQuery({
  queryKey: computed(() => ['schedule-entries', props.schoolUuid, baseline.value]),
  queryFn: () => {
    if (!baseline.value) throw new Error('Select a starting timetable.');
    return getScheduleEntries(props.schoolUuid, baseline.value);
  },
  enabled: computed(() => settingsOpen.value && Boolean(baseline.value) && scope.value !== 'full'),
});
const resources = computed(() => {
  const options = new Map<string, string>();
  for (const entry of baselineEntries.data.value ?? []) {
    if (scope.value === 'teacher') options.set(entry.teacher_uuid, entry.teacher_name);
    if (scope.value === 'section') options.set(entry.target_uuid, entry.target_name);
  }
  return [...options].sort((left, right) => left[1].localeCompare(right[1]));
});
const labels: Record<BackendSchedulingJob['status'], string> = {
  queued: 'Queued',
  leased: 'Generating',
  result_ready: 'Draft ready',
  completed: 'Draft saved',
  infeasible: 'No feasible timetable',
  timed_out: 'Time limit reached',
  cancelled: 'Cancelled',
  failed: 'Failed',
};
const descriptions: Partial<Record<BackendSchedulingJob['status'], string>> = {
  queued: 'Waiting for a scheduling worker to pick up this run.',
  leased: 'Searching for a complete timetable that meets the scheduling constraints.',
  result_ready: 'Open the draft to save it and review the timetable.',
  infeasible: 'The solver found no complete timetable that meets the current constraints.',
  timed_out: 'The solver reached its time limit before finding a complete timetable.',
};
const statusLabel = computed(() => {
  const job = displayedJob.value;
  if (!job) return 'Submitting generation request…';
  if (activeJob.value && job.cancel_requested_at) return 'Cancellation requested';
  if (activeJob.value && job.inputs_stale) return 'Scheduling inputs changed';
  return labels[job.status];
});
const statusDescription = computed(() => {
  const job = displayedJob.value;
  if (!job) return undefined;
  if (activeJob.value && job.cancel_requested_at) return 'Waiting for the worker to stop this run.';
  if (activeJob.value && job.inputs_stale) return 'Cancel this run and generate again.';
  return descriptions[job.status];
});
const showSpinner = computed(
  () =>
    pendingAction.value === 'queue' ||
    activeJob.value?.status === 'queued' ||
    activeJob.value?.status === 'leased',
);
const fieldClass =
  'mt-1 block w-full rounded-md border border-slate-400 bg-transparent p-2 text-sm focus-visible:outline focus-visible:outline-2 disabled:opacity-60';

function baselineChanged(): void {
  if (!baseline.value) form.setFieldValue('regeneration_scope', 'full');
  form.setFieldValue('scope_resource_uuid', null);
}

async function queue(settings: GenerationSettings, advanced: boolean): Promise<void> {
  if (!canQueue.value || (advanced && !hasAdvanced.value)) return;
  pendingAction.value = 'queue';
  actionError.value = '';
  const serialized = JSON.stringify({ settings, advanced });
  if (pendingRequest?.settings !== serialized) {
    pendingRequest = { settings: serialized, key: crypto.randomUUID() };
  }
  try {
    await enqueueGenerationJob(props.schoolUuid, props.academicTermUuid, settings, {
      advanced,
      idempotencyKey: pendingRequest.key,
    });
    pendingRequest = undefined;
    settingsOpen.value = false;
    await jobs.refetch();
  } catch (error) {
    actionError.value = error instanceof Error ? error.message : 'The draft could not be queued.';
  } finally {
    pendingAction.value = null;
  }
}

const queueAdvanced = form.handleSubmit((settings) =>
  queue(
    {
      ...settings,
      scope_resource_uuid:
        settings.regeneration_scope === 'full' ? null : settings.scope_resource_uuid,
    },
    true,
  ),
);

async function changeJob(job: BackendSchedulingJob, action: 'open' | 'cancel'): Promise<void> {
  if (pending.value) return;
  pendingAction.value = action;
  actionError.value = '';
  try {
    if (action === 'cancel') {
      await cancelGenerationJob(props.schoolUuid, job.job_uuid);
      await jobs.refetch();
      return;
    }
    const saved = await finalizeGenerationJob(props.schoolUuid, job.job_uuid);
    await Promise.all([
      jobs.refetch(),
      queryClient.invalidateQueries({
        queryKey: ['schedule-versions', props.schoolUuid, props.academicTermUuid],
      }),
    ]);
    if (active)
      await router.push({ name: 'timetable', query: { version: saved.schedule_version_uuid } });
  } catch (error) {
    actionError.value = error instanceof Error ? error.message : 'The job could not be updated.';
  } finally {
    pendingAction.value = null;
  }
}
</script>

<template>
  <section
    class="rounded-xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
    aria-labelledby="generation-jobs-heading"
  >
    <div class="flex flex-wrap items-center justify-between gap-3">
      <h2 id="generation-jobs-heading" class="text-lg font-semibold">Draft generation</h2>
      <div v-if="available" class="flex flex-wrap gap-2">
        <BaseButton
          v-if="hasAdvanced"
          variant="secondary"
          :disabled="!canQueue"
          @click="settingsOpen = true"
          >Advanced options</BaseButton
        >
        <BaseButton :disabled="!canQueue" @click="queue(standardSettings, false)"
          >Generate draft</BaseButton
        >
      </div>
    </div>
    <p v-if="!deploymentReady" class="mt-3 text-sm">
      Draft generation is unavailable in this deployment.
    </p>
    <p v-else-if="!canGenerate" class="mt-3 text-sm">
      Only school administrators and schedulers can generate drafts.
    </p>
    <template v-else>
      <p v-if="jobs.isPending.value" role="status" class="mt-3 text-sm">Loading generation jobs…</p>
      <AppAlert v-if="jobs.error.value" tone="danger" class="mt-3">
        {{ jobs.error.value.message }}
        <BaseButton size="sm" variant="secondary" class="ml-2" @click="jobs.refetch()"
          >Retry</BaseButton
        >
      </AppAlert>
      <div
        v-if="displayedJob || pendingAction === 'queue'"
        class="mt-4 rounded-lg bg-slate-50 p-4 dark:bg-slate-800"
      >
        <div class="flex flex-wrap items-start justify-between gap-3">
          <div>
            <p role="status" class="flex items-center gap-2 text-sm font-semibold">
              <LoaderCircle
                v-if="showSpinner"
                :size="20"
                class="shrink-0 animate-spin text-brand-700 motion-reduce:animate-none dark:text-brand-300"
                aria-hidden="true"
              />
              {{ statusLabel }}
            </p>
            <p v-if="statusDescription" class="mt-1 text-sm text-slate-600 dark:text-slate-300">
              {{ statusDescription }}
            </p>
          </div>
          <div v-if="activeJob" class="flex flex-wrap gap-2">
            <BaseButton
              v-if="activeJob.status === 'result_ready' && !activeJob.inputs_stale"
              size="sm"
              :disabled="pending"
              @click="changeJob(activeJob, 'open')"
              >{{ pendingAction === 'open' ? 'Saving draft…' : 'Open draft' }}</BaseButton
            >
            <BaseButton
              size="sm"
              variant="secondary"
              :disabled="pending || Boolean(activeJob.cancel_requested_at)"
              @click="changeJob(activeJob, 'cancel')"
              >Cancel job</BaseButton
            >
          </div>
          <RouterLink
            v-else-if="displayedJob?.schedule_version_uuid"
            :to="{ name: 'timetable', query: { version: displayedJob.schedule_version_uuid } }"
            class="text-sm text-brand-700 underline dark:text-brand-300"
            >Open timetable</RouterLink
          >
        </div>
        <p
          v-if="displayedJob && !activeJob"
          class="mt-1 text-sm text-slate-600 dark:text-slate-300"
        >
          Requested
          <time :datetime="displayedJob.requested_at">{{
            new Date(displayedJob.requested_at).toLocaleString()
          }}</time>
        </p>
        <GenerationRunDetails v-if="displayedJob" :job="displayedJob" />
      </div>
      <AppAlert v-if="actionError && !settingsOpen" tone="danger" class="mt-3">{{
        actionError
      }}</AppAlert>
      <details v-if="jobHistory.length" class="mt-4 text-sm">
        <summary class="cursor-pointer font-medium focus-visible:outline focus-visible:outline-2">
          Recent runs
        </summary>
        <ul class="mt-2 space-y-2">
          <li
            v-for="job in jobHistory"
            :key="job.job_uuid"
            class="flex flex-wrap items-center gap-3"
          >
            <StatusBadge tone="neutral">{{ labels[job.status] }}</StatusBadge>
            <time :datetime="job.requested_at">{{
              new Date(job.requested_at).toLocaleString()
            }}</time>
            <RouterLink
              v-if="job.schedule_version_uuid"
              :to="{ name: 'timetable', query: { version: job.schedule_version_uuid } }"
              class="underline"
              >Open timetable</RouterLink
            >
          </li>
        </ul>
      </details>
    </template>

    <FormDrawer
      :open="settingsOpen"
      title="Advanced generation"
      description="Use a starting version to keep locked lessons or limit which lessons can move."
      :close-disabled="pending"
      @close="settingsOpen = false"
    >
      <form id="advanced-generation-form" class="space-y-4" @submit="queueAdvanced">
        <div>
          <label for="advanced-base-version" class="text-sm font-medium">Starting timetable</label>
          <select
            id="advanced-base-version"
            v-model="baseline"
            :class="fieldClass"
            :disabled="pending || versions.isFetching.value"
            :aria-invalid="Boolean(errors.base_schedule_version_uuid)"
            :aria-describedby="
              errors.base_schedule_version_uuid ? 'advanced-baseline-error' : undefined
            "
            @change="baselineChanged"
          >
            <option :value="null">Generate from scratch</option>
            <option
              v-for="version in versions.data.value ?? []"
              :key="version.version_uuid"
              :value="version.version_uuid"
            >
              Version {{ version.version_number }} ({{ version.status.replaceAll('_', ' ') }})
            </option>
          </select>
          <p
            v-if="errors.base_schedule_version_uuid"
            id="advanced-baseline-error"
            class="text-sm text-red-700 dark:text-red-300"
          >
            {{ errors.base_schedule_version_uuid }}
          </p>
          <p
            v-if="versions.error.value"
            class="text-sm text-red-700 dark:text-red-300"
            role="alert"
          >
            {{ versions.error.value.message }}
          </p>
        </div>
        <div v-if="baseline">
          <label for="advanced-generation-scope" class="text-sm font-medium"
            >Lessons to regenerate</label
          >
          <select
            id="advanced-generation-scope"
            v-model="scope"
            :class="fieldClass"
            :disabled="pending"
            @change="form.setFieldValue('scope_resource_uuid', null)"
          >
            <option value="full">Whole timetable</option>
            <option value="teacher">One teacher</option>
            <option value="section">One section or learning group</option>
          </select>
        </div>
        <div v-if="baseline && scope !== 'full'">
          <label for="advanced-scope-resource" class="text-sm font-medium">{{
            scope === 'teacher' ? 'Teacher' : 'Section or learning group'
          }}</label>
          <select
            id="advanced-scope-resource"
            v-model="resource"
            :class="fieldClass"
            :disabled="pending || baselineEntries.isFetching.value"
            :aria-invalid="Boolean(errors.scope_resource_uuid)"
            :aria-describedby="
              errors.scope_resource_uuid ? 'advanced-scope-resource-error' : undefined
            "
          >
            <option :value="null">Select a resource</option>
            <option v-for="[uuid, name] in resources" :key="uuid" :value="uuid">{{ name }}</option>
          </select>
          <p
            v-if="errors.scope_resource_uuid"
            id="advanced-scope-resource-error"
            class="text-sm text-red-700 dark:text-red-300"
          >
            {{ errors.scope_resource_uuid }}
          </p>
          <p
            v-if="baselineEntries.error.value"
            class="text-sm text-red-700 dark:text-red-300"
            role="alert"
          >
            {{ baselineEntries.error.value.message }}
          </p>
        </div>
        <div>
          <label for="advanced-seed" class="text-sm font-medium">Seed</label>
          <input
            id="advanced-seed"
            v-model.number="seed"
            type="number"
            :class="fieldClass"
            :disabled="pending"
            :aria-invalid="Boolean(errors.seed)"
            :aria-describedby="errors.seed ? 'advanced-seed-error' : undefined"
          />
          <p
            v-if="errors.seed"
            id="advanced-seed-error"
            class="text-sm text-red-700 dark:text-red-300"
          >
            {{ errors.seed }}
          </p>
        </div>
        <div>
          <label for="advanced-time-limit" class="text-sm font-medium"
            >Time limit (milliseconds)</label
          >
          <input
            id="advanced-time-limit"
            v-model.number="timeLimit"
            type="number"
            :class="fieldClass"
            :disabled="pending"
            :aria-invalid="Boolean(errors.time_limit_ms)"
            :aria-describedby="errors.time_limit_ms ? 'advanced-time-limit-error' : undefined"
          />
          <p
            v-if="errors.time_limit_ms"
            id="advanced-time-limit-error"
            class="text-sm text-red-700 dark:text-red-300"
          >
            {{ errors.time_limit_ms }}
          </p>
        </div>
        <AppAlert v-if="actionError" tone="danger">{{ actionError }}</AppAlert>
      </form>
      <template #footer>
        <BaseButton variant="secondary" :disabled="pending" @click="settingsOpen = false"
          >Cancel</BaseButton
        >
        <BaseButton
          type="submit"
          form="advanced-generation-form"
          :disabled="!canQueue || isSubmitting"
          >Generate draft</BaseButton
        >
      </template>
    </FormDrawer>
  </section>
</template>
