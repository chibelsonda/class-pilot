<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  ArrowRight,
  CheckCircle2,
  CircleAlert,
  Clock3,
  DoorOpen,
  FlaskConical,
  Settings2,
  Sparkles,
  Users,
} from 'lucide-vue-next';
import type { SchedulingProblem, SolverResult } from '@/engine/domain/types';
import { validateScheduleResult } from '@/engine/validators/resultValidator';
import { useContextStore } from '@/features/settings/stores/context';
import { getReadiness } from '@/features/scheduling-inputs/services/schedulingInputsService';
import { useSchedulingSyncStore } from '@/features/scheduling-inputs/stores/schedulingSync';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import { useToast } from '@/shared/composables/useToast';
import {
  isBackendReadinessEnabled,
  isBackendSchedulesEnabled,
  isBrowserSolverAvailable,
} from '@/shared/lib/env';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useScheduleWorker } from '../composables/useScheduleWorker';
import AdvancedGenerationJobsPanel from '../components/AdvancedGenerationJobsPanel.vue';
import { syntheticProblem } from '../fixtures/syntheticProblem';
import { generationSettingsSchema, type GenerationSettings } from '../schemas/generation';
import { getReadinessDestination } from '../lib/readinessNavigation';
import {
  getScheduleEntries,
  getSchedulingProblem,
  listScheduleVersions,
  saveGeneratedSchedule,
} from '../services/scheduleService';
import { useSchedulerStore } from '../stores/scheduler';

const context = useContextStore();
const scheduler = useSchedulerStore();
const schedulingSync = useSchedulingSyncStore();
const queryClient = useQueryClient();
const toast = useToast();
const { solve, cancel } = useScheduleWorker();
const errorMessage = ref<string | null>(null);
const settingsOpen = ref(false);
const activeProblem = ref<SchedulingProblem | null>(null);
const runSource = ref<'hosted' | 'fixture' | null>(null);
const hostedRunActive = ref(false);
const hostedRunInvalidated = ref(false);
const staleRunMessage =
  'Scheduling data changed during this run. The result was cleared; refresh readiness and generate again.';

const schoolUuid = computed(() => context.activeSchoolUuid);
const academicTermUuid = computed(() => context.activeTermUuid);
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canGenerate = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);
const hasHostedContext = computed(() =>
  Boolean(isBackendSchedulesEnabled && schoolUuid.value && academicTermUuid.value),
);
const hostedGenerationAvailable = computed(
  () => hasHostedContext.value && isBrowserSolverAvailable,
);
const readinessDataConfigured = isBackendReadinessEnabled;

watch(
  () => schedulingSync.latestChange,
  (change) => {
    if (
      !change ||
      change.school_uuid !== schoolUuid.value ||
      change.academic_term_uuid !== academicTermUuid.value ||
      runSource.value !== 'hosted' ||
      (!hostedRunActive.value && !activeProblem.value)
    ) {
      return;
    }

    hostedRunInvalidated.value = true;
    cancel();
    scheduler.isRunning = false;
    scheduler.latestResult = null;
    scheduler.progress = null;
    activeProblem.value = null;
    runSource.value = null;
    errorMessage.value = staleRunMessage;
  },
);

const readinessQuery = useQuery({
  queryKey: computed(() => ['scheduling-readiness', schoolUuid.value, academicTermUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !academicTermUuid.value) {
      throw new Error('Select a school and active term before validating readiness.');
    }
    return getReadiness(schoolUuid.value, academicTermUuid.value);
  },
  enabled: computed(() => Boolean(readinessDataConfigured && hasHostedContext.value)),
});

const readinessErrors = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'error') ?? [],
);
const readinessWarnings = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'warning') ?? [],
);
const readinessItems = computed(() =>
  (readinessQuery.data.value ?? []).map((item) => ({
    ...item,
    destination: getReadinessDestination(item.code),
  })),
);

const initialSettings: GenerationSettings = {
  seed: 2026,
  time_limit_ms: 15000,
  base_schedule_version_uuid: null,
  regeneration_scope: 'full',
  scope_resource_uuid: null,
};
const settings = ref<GenerationSettings>({ ...initialSettings });
const { defineField, errors, handleSubmit, isSubmitting, resetForm, setFieldValue } = useForm({
  validationSchema: toTypedSchema(generationSettingsSchema),
  initialValues: initialSettings,
});
const [seed] = defineField('seed');
const [timeLimit] = defineField('time_limit_ms');
const [baseVersionUuid] = defineField('base_schedule_version_uuid');
const [regenerationScope] = defineField('regeneration_scope');
const [scopeResourceUuid] = defineField('scope_resource_uuid');

const versionsQuery = useQuery({
  queryKey: computed(() => ['schedule-versions', schoolUuid.value, academicTermUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !academicTermUuid.value) {
      throw new Error('Select a school and active term before loading schedule versions.');
    }
    return listScheduleVersions(schoolUuid.value, academicTermUuid.value);
  },
  enabled: hasHostedContext,
});

const baselineEntriesQuery = useQuery({
  queryKey: computed(() => [
    'schedule-entries',
    schoolUuid.value,
    baseVersionUuid.value,
    'generation-baseline',
  ]),
  queryFn: () => {
    if (!schoolUuid.value || !baseVersionUuid.value) {
      throw new Error('Select a starting version before loading its entries.');
    }
    return getScheduleEntries(schoolUuid.value, baseVersionUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && baseVersionUuid.value)),
});

const scopeResourceOptions = computed(() => {
  const unique = new Map<string, string>();
  for (const entry of baselineEntriesQuery.data.value ?? []) {
    if (regenerationScope.value === 'teacher') {
      unique.set(entry.teacher_uuid, entry.teacher_name);
    } else if (regenerationScope.value === 'section') {
      unique.set(entry.target_uuid, entry.target_name);
    }
  }
  return [...unique]
    .map(([uuid, name]) => ({ uuid, name }))
    .sort((a, b) => a.name.localeCompare(b.name));
});

const saveSettings = handleSubmit((values) => {
  const parsed = generationSettingsSchema.parse(values);
  settings.value = {
    ...parsed,
    scope_resource_uuid: parsed.regeneration_scope === 'full' ? null : parsed.scope_resource_uuid,
  };
  settingsOpen.value = false;
});

function handleBaseVersionChange(): void {
  if (!baseVersionUuid.value) {
    setFieldValue('regeneration_scope', 'full');
  }
  setFieldValue('scope_resource_uuid', null);
}

function handleScopeChange(): void {
  setFieldValue('scope_resource_uuid', null);
}

function openSettings(): void {
  resetForm({ values: settings.value });
  settingsOpen.value = true;
}

const requiredMeetings = computed(() =>
  (activeProblem.value?.assignments ?? []).reduce(
    (total, assignment) => total + assignment.meetings_per_week,
    0,
  ),
);
const completion = computed(() =>
  scheduler.progress
    ? Math.round((scheduler.progress.assigned / Math.max(1, scheduler.progress.total)) * 100)
    : 0,
);
const summary = computed(() => [
  { label: 'Teachers', value: activeProblem.value?.teachers.length ?? '—', icon: Users },
  { label: 'Rooms', value: activeProblem.value?.rooms.length ?? '—', icon: DoorOpen },
  {
    label: 'Required meetings',
    value: activeProblem.value ? requiredMeetings.value : '—',
    icon: Clock3,
  },
  {
    label: 'Readiness errors',
    value: readinessQuery.isLoading.value ? '…' : readinessErrors.value.length,
    icon: CircleAlert,
  },
]);

async function runProblem(problem: SchedulingProblem): Promise<SolverResult> {
  activeProblem.value = problem;
  scheduler.isRunning = true;
  scheduler.latestResult = null;
  scheduler.progress = null;
  const result = await solve(problem, (progress) => {
    scheduler.progress = progress;
  });
  const independentDiagnostics = validateScheduleResult(problem, result.entries);
  const verified = {
    ...result,
    diagnostics: [...result.diagnostics, ...independentDiagnostics],
  };
  scheduler.latestResult = verified;
  scheduler.progress = verified;
  return verified;
}

async function generateHostedDraft(): Promise<void> {
  if (!schoolUuid.value || !academicTermUuid.value) return;
  errorMessage.value = null;
  runSource.value = 'hosted';
  hostedRunActive.value = true;
  hostedRunInvalidated.value = false;
  try {
    const problem = await getSchedulingProblem(
      schoolUuid.value,
      academicTermUuid.value,
      settings.value,
    );
    const result = await runProblem(problem);
    if (hostedRunInvalidated.value) throw new Error(staleRunMessage);
    if (
      result.status !== 'feasible' ||
      result.diagnostics.some((item) => item.severity === 'error')
    ) {
      throw new Error(
        'The result was not complete and independently valid, so no draft was saved.',
      );
    }
    const saved = await saveGeneratedSchedule(problem, result, settings.value);
    if (hostedRunInvalidated.value) throw new Error(staleRunMessage);
    toast.success(
      `Draft schedule v${saved.version_number} saved with ${saved.entry_count} meetings.`,
    );
    await queryClient.invalidateQueries({ queryKey: ['schedule-versions', schoolUuid.value] });
  } catch (error) {
    errorMessage.value = hostedRunInvalidated.value
      ? staleRunMessage
      : error instanceof Error
        ? error.message
        : 'Schedule generation failed.';
  } finally {
    hostedRunActive.value = false;
    scheduler.isRunning = false;
  }
}

async function runSyntheticFixture(): Promise<void> {
  errorMessage.value = null;
  runSource.value = 'fixture';
  try {
    await runProblem(syntheticProblem);
    toast.success('Synthetic fixture completed. No school data was written.');
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : 'Fixture generation failed.';
  } finally {
    scheduler.isRunning = false;
  }
}

function cancelGeneration(): void {
  cancel();
}
</script>

<template>
  <section aria-labelledby="generator-title">
    <div class="flex flex-col justify-between gap-5 lg:flex-row lg:items-end">
      <div>
        <div class="mb-2 flex items-center gap-2">
          <StatusBadge :tone="hasHostedContext ? 'success' : 'warning'">
            {{ hasHostedContext ? 'Authorized school data' : 'Fixture mode only' }}
          </StatusBadge>
          <span class="text-xs text-slate-500">Seed {{ settings.seed }}</span>
        </div>
        <h1
          id="generator-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Generate a master schedule
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Validate the active term and use the configured generation workflow. The local synthetic
          fixture is always available; persisted draft generation requires an enabled solver.
        </p>
      </div>
      <div class="flex flex-wrap gap-3">
        <BaseButton variant="secondary" :disabled="scheduler.isRunning" @click="openSettings">
          <Settings2 :size="17" />Settings
        </BaseButton>
        <BaseButton
          variant="secondary"
          :disabled="scheduler.isRunning"
          @click="runSyntheticFixture"
        >
          <FlaskConical :size="17" />Run test fixture
        </BaseButton>
        <BaseButton v-if="scheduler.isRunning" variant="secondary" @click="cancelGeneration">
          Cancel run
        </BaseButton>
        <BaseButton
          v-else
          :disabled="
            !hostedGenerationAvailable ||
            !canGenerate ||
            readinessQuery.isLoading.value ||
            readinessErrors.length > 0
          "
          @click="generateHostedDraft"
        >
          <Sparkles :size="17" />Generate draft
        </BaseButton>
      </div>
    </div>

    <AppAlert v-if="hasHostedContext && !isBrowserSolverAvailable" tone="info" class="mt-5">
      Persisted browser draft generation is disabled in this local build until the authenticated
      integration smoke test is complete. Run the synthetic fixture to validate the solver; it does
      not write school data.
    </AppAlert>

    <div class="mt-8 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
      <div
        v-for="item in summary"
        :key="item.label"
        class="rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
      >
        <div class="flex items-center justify-between">
          <span class="text-sm font-normal text-slate-500">{{ item.label }}</span>
          <component :is="item.icon" :size="19" class="text-brand-700 dark:text-brand-400" />
        </div>
        <p class="mt-4 text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white">
          {{ item.value }}
        </p>
      </div>
    </div>

    <AppAlert v-if="readinessQuery.error.value" tone="danger" class="mt-6">
      {{ readinessQuery.error.value.message }}
    </AppAlert>

    <div class="mt-6 grid gap-6 xl:grid-cols-[1.15fr_0.85fr]">
      <div
        class="rounded-xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
      >
        <div class="flex items-center justify-between gap-4">
          <div>
            <h2 class="text-lg font-bold text-slate-950 dark:text-white">Solver run</h2>
            <p class="mt-1 text-sm text-slate-500">
              Deterministic MRV backtracking with hard-constraint pruning.
            </p>
          </div>
          <StatusBadge
            :tone="
              scheduler.latestResult?.status === 'feasible'
                ? 'success'
                : scheduler.isRunning
                  ? 'info'
                  : 'neutral'
            "
          >
            {{ scheduler.latestResult?.status ?? (scheduler.isRunning ? 'running' : 'ready') }}
          </StatusBadge>
        </div>

        <div
          class="mt-6 h-2 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800"
          role="progressbar"
          aria-label="Schedule generation progress"
          :aria-valuenow="completion"
          aria-valuemin="0"
          aria-valuemax="100"
        >
          <div
            class="h-full rounded-full bg-brand-600 transition-[width]"
            :style="{ width: `${completion}%` }"
          />
        </div>
        <div
          class="mt-3 flex justify-between text-xs font-normal text-slate-500"
          role="status"
          aria-live="polite"
          aria-atomic="true"
        >
          <span
            >{{ scheduler.progress?.assigned ?? 0 }} of
            {{ scheduler.progress?.total ?? requiredMeetings }} assigned</span
          >
          <span>{{ scheduler.progress?.explored_nodes ?? 0 }} search nodes</span>
        </div>

        <div
          v-if="scheduler.latestResult"
          class="mt-6 grid grid-cols-2 gap-4 rounded-xl bg-slate-50 p-4 dark:bg-slate-800/60 sm:grid-cols-4"
        >
          <div>
            <p class="text-xs font-normal text-slate-500">Source</p>
            <p class="mt-1 text-sm font-bold capitalize text-slate-900 dark:text-white">
              {{ runSource }}
            </p>
          </div>
          <div>
            <p class="text-xs font-normal text-slate-500">Scheduled</p>
            <p class="mt-1 text-sm font-bold text-slate-900 dark:text-white">
              {{ scheduler.latestResult.assigned }}
            </p>
          </div>
          <div>
            <p class="text-xs font-normal text-slate-500">Elapsed</p>
            <p class="mt-1 text-sm font-bold text-slate-900 dark:text-white">
              {{ Math.round(scheduler.latestResult.elapsed_ms) }} ms
            </p>
          </div>
          <div>
            <p class="text-xs font-normal text-slate-500">Seed</p>
            <p class="mt-1 text-sm font-bold text-slate-900 dark:text-white">
              {{ scheduler.latestResult.seed }}
            </p>
          </div>
        </div>

        <AppAlert v-if="errorMessage" tone="danger" class="mt-5">
          {{ errorMessage }}
        </AppAlert>
      </div>

      <div
        class="rounded-xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
      >
        <div class="flex items-center justify-between gap-3">
          <h2 class="text-lg font-bold text-slate-950 dark:text-white">Readiness</h2>
          <StatusBadge
            :tone="
              readinessErrors.length ? 'danger' : readinessWarnings.length ? 'warning' : 'success'
            "
          >
            {{
              readinessErrors.length
                ? `${readinessErrors.length} blocked`
                : readinessWarnings.length
                  ? `${readinessWarnings.length} warning`
                  : 'Ready'
            }}
          </StatusBadge>
        </div>
        <p v-if="!hasHostedContext" class="mt-5 text-sm leading-6 text-slate-600">
          Connect the local backend and select an active school term to enable schedule generation.
        </p>
        <p
          v-else-if="readinessQuery.isLoading.value"
          class="mt-5 text-sm text-slate-500"
          role="status"
        >
          Checking the active term…
        </p>
        <div v-else-if="readinessItems.length" class="mt-5 space-y-3">
          <template v-for="item in readinessItems" :key="`${item.code}-${item.entity_uuid}`">
            <RouterLink
              v-if="item.destination"
              :to="{ name: item.destination.routeName }"
              class="group block rounded-xl focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-violet-600 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-slate-900"
              :aria-label="`${item.message} ${item.destination.label}.`"
              :data-readiness-code="item.code"
              data-test="readiness-action"
            >
              <AppAlert
                :tone="item.severity === 'error' ? 'danger' : 'warning'"
                class="transition-colors group-hover:border-current"
              >
                <span
                  class="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between sm:gap-4"
                >
                  <span>{{ item.message }}</span>
                  <span class="inline-flex shrink-0 items-center gap-1 font-semibold underline">
                    {{ item.destination.label }}
                    <ArrowRight :size="16" aria-hidden="true" />
                  </span>
                </span>
              </AppAlert>
            </RouterLink>
            <AppAlert
              v-else
              :tone="item.severity === 'error' ? 'danger' : 'warning'"
              :data-readiness-code="item.code"
            >
              {{ item.message }}
            </AppAlert>
          </template>
        </div>
        <div
          v-else-if="hasHostedContext"
          class="mt-5 flex items-center gap-3 text-sm font-semibold text-emerald-700"
        >
          <CheckCircle2 :size="18" />All pre-generation checks passed.
        </div>
        <div
          v-if="scheduler.latestResult?.diagnostics.length"
          class="mt-6 border-t border-slate-100 pt-5 dark:border-slate-800"
        >
          <p class="text-sm font-bold text-slate-900 dark:text-white">Run diagnostics</p>
          <p
            v-for="diagnostic in scheduler.latestResult.diagnostics"
            :key="`${diagnostic.code}-${diagnostic.message}`"
            class="mt-2 text-sm leading-6 text-slate-600 dark:text-slate-400"
          >
            {{ diagnostic.message }}
          </p>
        </div>
      </div>
    </div>

    <AdvancedGenerationJobsPanel
      :school-uuid="schoolUuid"
      :academic-term-uuid="academicTermUuid"
      :can-generate="canGenerate"
      :readiness-blocked="readinessErrors.length > 0"
      :versions="versionsQuery.data.value ?? []"
      :versions-loading="versionsQuery.isLoading.value"
    />

    <FormDrawer
      :open="settingsOpen"
      title="Generation settings"
      description="These settings affect only the next solver run."
      :close-disabled="isSubmitting"
      @close="settingsOpen = false"
    >
      <form id="generation-settings-form" class="space-y-5" @submit="saveSettings">
        <div>
          <label
            for="generation-base-version"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >Starting schedule version</label
          >
          <select
            id="generation-base-version"
            v-model="baseVersionUuid"
            :disabled="versionsQuery.isLoading.value"
            :aria-invalid="Boolean(errors.base_schedule_version_uuid)"
            :aria-describedby="
              errors.base_schedule_version_uuid
                ? 'generation-base-version-error'
                : 'generation-base-version-hint'
            "
            :class="
              errors.base_schedule_version_uuid
                ? 'border-red-500 ring-1 ring-red-500'
                : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 disabled:bg-slate-100 dark:bg-slate-900 dark:text-white"
            @change="handleBaseVersionChange"
          >
            <option :value="null">No baseline — generate from scratch</option>
            <option
              v-for="version in versionsQuery.data.value ?? []"
              :key="version.version_uuid"
              :value="version.version_uuid"
            >
              Version {{ version.version_number }} · {{ version.status.replace('_', ' ') }} ·
              {{ version.entry_count }} meetings
            </option>
          </select>
          <p
            v-if="errors.base_schedule_version_uuid"
            id="generation-base-version-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ errors.base_schedule_version_uuid }}
          </p>
          <p
            v-else
            id="generation-base-version-hint"
            class="mt-1.5 text-xs leading-5 text-slate-500"
          >
            A baseline lets the solver preserve locked entries or regenerate one resource only.
          </p>
        </div>
        <div>
          <label
            for="generation-scope"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >Regeneration scope</label
          >
          <select
            id="generation-scope"
            v-model="regenerationScope"
            :disabled="!baseVersionUuid"
            :aria-invalid="Boolean(errors.regeneration_scope)"
            :aria-describedby="errors.regeneration_scope ? 'generation-scope-error' : undefined"
            :class="
              errors.regeneration_scope ? 'border-red-500 ring-1 ring-red-500' : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 disabled:bg-slate-100 dark:bg-slate-900 dark:text-white"
            @change="handleScopeChange"
          >
            <option value="full">Full schedule</option>
            <option value="teacher">One teacher</option>
            <option value="section">One class or learning group</option>
          </select>
          <p
            v-if="errors.regeneration_scope"
            id="generation-scope-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ errors.regeneration_scope }}
          </p>
        </div>
        <div v-if="regenerationScope !== 'full'">
          <label
            for="generation-scope-resource"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
          >
            {{ regenerationScope === 'teacher' ? 'Teacher' : 'Class or learning group' }}
          </label>
          <select
            id="generation-scope-resource"
            v-model="scopeResourceUuid"
            :disabled="baselineEntriesQuery.isLoading.value"
            :aria-invalid="Boolean(errors.scope_resource_uuid)"
            :aria-describedby="
              errors.scope_resource_uuid
                ? 'generation-scope-resource-error'
                : 'generation-scope-resource-hint'
            "
            :class="
              errors.scope_resource_uuid ? 'border-red-500 ring-1 ring-red-500' : 'border-slate-300'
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
            v-if="errors.scope_resource_uuid"
            id="generation-scope-resource-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ errors.scope_resource_uuid }}
          </p>
          <p
            v-else
            id="generation-scope-resource-hint"
            class="mt-1.5 text-xs leading-5 text-slate-500"
          >
            Entries outside this scope remain fixed during the run and keep their original lock
            state in the new draft.
          </p>
        </div>
        <div
          v-if="versionsQuery.error.value || baselineEntriesQuery.error.value"
          class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          {{ versionsQuery.error.value?.message ?? baselineEntriesQuery.error.value?.message }}
        </div>
        <div>
          <label
            for="generation-seed"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >Deterministic seed</label
          >
          <input
            id="generation-seed"
            v-model="seed"
            type="number"
            :aria-invalid="Boolean(errors.seed)"
            :aria-describedby="errors.seed ? 'generation-seed-error' : undefined"
            :class="errors.seed ? 'border-red-500 ring-1 ring-red-500' : 'border-slate-300'"
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
          />
          <p v-if="errors.seed" id="generation-seed-error" class="mt-1.5 text-sm text-red-600">
            {{ errors.seed }}
          </p>
        </div>
        <div>
          <label
            for="generation-time-limit"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >Time limit (milliseconds)</label
          >
          <input
            id="generation-time-limit"
            v-model="timeLimit"
            type="number"
            step="1000"
            :aria-invalid="Boolean(errors.time_limit_ms)"
            :aria-describedby="errors.time_limit_ms ? 'generation-time-limit-error' : undefined"
            :class="
              errors.time_limit_ms ? 'border-red-500 ring-1 ring-red-500' : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
          />
          <p
            v-if="errors.time_limit_ms"
            id="generation-time-limit-error"
            class="mt-1.5 text-sm text-red-600"
          >
            {{ errors.time_limit_ms }}
          </p>
        </div>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="settingsOpen = false"
            >Cancel</BaseButton
          >
          <BaseButton type="submit" form="generation-settings-form" :disabled="isSubmitting">{{
            isSubmitting ? 'Saving…' : 'Save'
          }}</BaseButton>
        </div>
      </template>
    </FormDrawer>
  </section>
</template>
