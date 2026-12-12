<script setup lang="ts">
import { computed, ref } from 'vue';
import { useForm } from 'vee-validate';
import { FlaskConical, Settings2 } from 'lucide-vue-next';
import { validateScheduleResult } from '@/engine/validators/resultValidator';
import { useSchedulingReadiness } from '@/features/scheduling-inputs/composables/useSchedulingReadiness';
import { useContextStore } from '@/features/settings/stores/context';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import { isBackendReadinessEnabled } from '@/shared/lib/env';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import GenerationJobsPanel from '../components/GenerationJobsPanel.vue';
import { useScheduleWorker } from '../composables/useScheduleWorker';
import { getReadinessDestination } from '../lib/readinessNavigation';
import { solverSettingsSchema } from '../schemas/generation';
import { useSchedulerStore } from '../stores/scheduler';

const context = useContextStore();
const scheduler = useSchedulerStore();
const { solve, cancel } = useScheduleWorker();
const fixtureAvailable = import.meta.env.DEV || import.meta.env.MODE === 'test';
const settingsOpen = ref(false);
const fixtureError = ref('');
const schoolUuid = computed(() => context.activeSchoolUuid);
const termUuid = computed(() => context.activeTermUuid);
const hasSchool = computed(() => Boolean(schoolUuid.value && termUuid.value));
const canGenerate = computed(
  () =>
    context.activeSchool?.role_codes.some(
      (role) => role === 'school_administrator' || role === 'school_scheduler',
    ) ?? false,
);

const readiness = useSchedulingReadiness(schoolUuid, termUuid, isBackendReadinessEnabled);
const issues = computed(() =>
  (readiness.data.value ?? []).map((issue) => ({
    ...issue,
    destination: getReadinessDestination(issue.code),
  })),
);
const ready = computed(
  () =>
    readiness.isSuccess.value &&
    !readiness.isFetching.value &&
    !issues.value.some((issue) => issue.severity === 'error'),
);

const settings = ref({ seed: 2026, time_limit_ms: 15_000 });
const { defineField, errors, handleSubmit, resetForm } = useForm({
  validationSchema: toTypedSchema(solverSettingsSchema),
  initialValues: settings.value,
});
const [seed] = defineField('seed');
const [timeLimit] = defineField('time_limit_ms');
const saveSettings = handleSubmit((values) => {
  settings.value = values;
  settingsOpen.value = false;
});

function openSettings(): void {
  resetForm({ values: settings.value });
  settingsOpen.value = true;
}

async function runFixture(): Promise<void> {
  if (scheduler.isRunning) return;
  scheduler.isRunning = true;
  scheduler.latestResult = null;
  scheduler.progress = null;
  fixtureError.value = '';
  try {
    const { syntheticProblem } = await import('../fixtures/syntheticProblem');
    const problem = { ...syntheticProblem, ...settings.value };
    scheduler.fixtureProblem = problem;
    const result = await solve(problem, (progress) => {
      scheduler.progress = progress;
    });
    scheduler.latestResult = {
      ...result,
      diagnostics: [...result.diagnostics, ...validateScheduleResult(problem, result.entries)],
    };
  } catch (error) {
    fixtureError.value = error instanceof Error ? error.message : 'The synthetic run failed.';
  } finally {
    scheduler.isRunning = false;
  }
}
</script>

<template>
  <section aria-labelledby="generator-title" class="space-y-6">
    <header>
      <h1
        id="generator-title"
        class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
      >
        Generate a master schedule
      </h1>
      <p class="mt-2 text-sm text-slate-600 dark:text-slate-300">
        Check the term’s inputs, generate a draft, and open it in the timetable for review.
      </p>
    </header>

    <section
      v-if="hasSchool"
      aria-labelledby="generation-readiness"
      class="rounded-xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
    >
      <h2 id="generation-readiness" class="text-lg font-semibold">Scheduling readiness</h2>
      <p v-if="!isBackendReadinessEnabled" class="mt-2 text-sm">
        Readiness checks are unavailable in this deployment.
      </p>
      <p v-else-if="readiness.isFetching.value" role="status" class="mt-2 text-sm">
        Checking scheduling inputs…
      </p>
      <AppAlert v-else-if="readiness.error.value" tone="danger" class="mt-3">
        {{ readiness.error.value.message }}
        <BaseButton size="sm" variant="secondary" class="ml-2" @click="readiness.refetch()"
          >Retry</BaseButton
        >
      </AppAlert>
      <p v-else-if="ready" role="status" class="mt-2 text-sm">Ready to generate.</p>
      <ul v-if="issues.length" class="mt-3 space-y-2">
        <li
          v-for="issue in issues"
          :key="`${issue.code}-${issue.entity_uuid}`"
          :data-readiness-code="issue.code"
        >
          <div class="rounded-lg bg-slate-50 px-3 py-2 text-sm dark:bg-slate-800">
            <span class="font-semibold">{{
              issue.severity === 'error' ? 'Required' : 'Warning'
            }}</span>
            {{ issue.message }}
            <RouterLink
              v-if="issue.destination"
              :to="{ name: issue.destination.routeName }"
              :aria-label="`${issue.destination.label}. ${issue.message}`"
              data-test="readiness-action"
              class="ml-1 text-brand-700 underline focus-visible:outline focus-visible:outline-2 dark:text-brand-300"
              >{{ issue.destination.label }}</RouterLink
            >
          </div>
        </li>
      </ul>
    </section>
    <p v-else class="text-sm text-slate-600 dark:text-slate-300">
      Select a school and an academic term to generate a schedule.
    </p>

    <GenerationJobsPanel
      v-if="schoolUuid && termUuid"
      :key="`${schoolUuid}:${termUuid}`"
      :school-uuid="schoolUuid"
      :academic-term-uuid="termUuid"
      :can-generate="canGenerate"
      :ready="ready"
    />

    <section
      v-if="fixtureAvailable"
      aria-labelledby="fixture-heading"
      class="rounded-xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
    >
      <h2 id="fixture-heading" class="text-lg font-semibold">Synthetic solver fixture</h2>
      <div class="mt-3 flex flex-wrap gap-2">
        <BaseButton variant="secondary" :disabled="scheduler.isRunning" @click="openSettings"
          ><Settings2 :size="17" />Settings</BaseButton
        >
        <BaseButton variant="secondary" :disabled="scheduler.isRunning" @click="runFixture"
          ><FlaskConical :size="17" />Run test fixture</BaseButton
        >
        <BaseButton v-if="scheduler.isRunning" variant="secondary" @click="cancel"
          >Cancel run</BaseButton
        >
      </div>
      <p class="mt-3 text-sm" role="status">
        <span v-if="scheduler.latestResult">{{ scheduler.latestResult.status }}</span>
        <span v-else-if="scheduler.isRunning">Running test fixture…</span>
      </p>
      <AppAlert v-if="fixtureError" tone="danger" class="mt-2">{{ fixtureError }}</AppAlert>
    </section>

    <FormDrawer
      :open="settingsOpen"
      title="Generation settings"
      description="These settings affect only the next solver run."
      @close="settingsOpen = false"
    >
      <form id="generation-settings-form" class="space-y-5" @submit="saveSettings">
        <div>
          <label for="generation-seed" class="text-sm font-medium">Seed</label>
          <input
            id="generation-seed"
            v-model.number="seed"
            type="number"
            class="mt-1 block w-full rounded-md border border-slate-400 bg-transparent p-2 focus-visible:outline focus-visible:outline-2"
            :aria-invalid="Boolean(errors.seed)"
            :aria-describedby="errors.seed ? 'generation-seed-error' : undefined"
          />
          <p
            v-if="errors.seed"
            id="generation-seed-error"
            class="mt-1 text-sm text-red-700 dark:text-red-300"
          >
            {{ errors.seed }}
          </p>
        </div>
        <div>
          <label for="generation-time-limit" class="text-sm font-medium"
            >Time limit (milliseconds)</label
          >
          <input
            id="generation-time-limit"
            v-model.number="timeLimit"
            type="number"
            class="mt-1 block w-full rounded-md border border-slate-400 bg-transparent p-2 focus-visible:outline focus-visible:outline-2"
            :aria-invalid="Boolean(errors.time_limit_ms)"
            :aria-describedby="errors.time_limit_ms ? 'generation-time-limit-error' : undefined"
          />
          <p
            v-if="errors.time_limit_ms"
            id="generation-time-limit-error"
            class="mt-1 text-sm text-red-700 dark:text-red-300"
          >
            {{ errors.time_limit_ms }}
          </p>
        </div>
      </form>
      <template #footer>
        <BaseButton variant="secondary" @click="settingsOpen = false">Cancel</BaseButton>
        <BaseButton type="submit" form="generation-settings-form">Save</BaseButton>
      </template>
    </FormDrawer>
  </section>
</template>
