<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useIntervalFn } from '@vueuse/core';
import type { BackendSchedulingJob } from '../schemas/backendGenerationJobs';

const props = defineProps<{ job: BackendSchedulingJob }>();
const scopeLabels: Record<BackendSchedulingJob['regeneration_scope'], string> = {
  full: 'Full timetable',
  teacher: 'One teacher',
  section: 'One section or learning group',
};
const numberFormat = new Intl.NumberFormat();
const now = ref(Date.now());
const { pause, resume } = useIntervalFn(() => (now.value = Date.now()), 1000, {
  immediate: false,
  immediateCallback: true,
});

const timerStart = computed(() => {
  if (props.job.status === 'queued') return props.job.requested_at;
  if (props.job.status === 'leased') return props.job.started_at;
  return null;
});
const elapsedSeconds = computed(() => {
  const startedAt = timerStart.value ? Date.parse(timerStart.value) : NaN;
  return Number.isFinite(startedAt) ? Math.floor(Math.max(0, now.value - startedAt) / 1000) : null;
});
watch(
  timerStart,
  (start) => {
    if (start) resume();
    else pause();
  },
  { immediate: true },
);

function formatSeconds(totalSeconds: number): string {
  const hours = Math.floor(totalSeconds / 3600);
  const minutes = Math.floor((totalSeconds % 3600) / 60);
  const seconds = totalSeconds % 60;
  return [
    hours ? `${hours}h` : '',
    minutes ? `${minutes}m` : '',
    seconds || (!hours && !minutes) ? `${numberFormat.format(seconds)}s` : '',
  ]
    .filter(Boolean)
    .join(' ');
}
</script>

<template>
  <dl
    class="mt-3 grid grid-cols-2 gap-x-4 gap-y-3 border-t border-slate-200 pt-3 text-sm dark:border-slate-700 sm:flex sm:flex-wrap sm:gap-x-7"
    aria-label="Generation details"
  >
    <div v-if="elapsedSeconds !== null">
      <dt class="text-slate-600 dark:text-slate-300">
        {{ job.status === 'queued' ? 'Since requested' : 'Elapsed time' }}
      </dt>
      <dd class="mt-0.5 font-semibold tabular-nums">
        <time :datetime="`PT${elapsedSeconds}S`">{{ formatSeconds(elapsedSeconds) }}</time>
      </dd>
    </div>
    <div v-else-if="job.result_metrics.elapsed_ms !== undefined">
      <dt class="text-slate-600 dark:text-slate-300">Solver runtime</dt>
      <dd class="mt-0.5 font-semibold tabular-nums">
        {{ formatSeconds(job.result_metrics.elapsed_ms / 1000) }}
      </dd>
    </div>
    <div v-if="job.expected_meeting_count !== undefined">
      <dt class="text-slate-600 dark:text-slate-300">Required meetings</dt>
      <dd class="mt-0.5 font-semibold tabular-nums">
        {{ numberFormat.format(job.expected_meeting_count) }}
      </dd>
    </div>
    <div>
      <dt class="text-slate-600 dark:text-slate-300">Solver time limit</dt>
      <dd class="mt-0.5 font-semibold tabular-nums">
        {{ formatSeconds(job.time_limit_ms / 1000) }}
      </dd>
    </div>
    <div>
      <dt class="text-slate-600 dark:text-slate-300">Scope</dt>
      <dd class="mt-0.5 font-semibold">{{ scopeLabels[job.regeneration_scope] }}</dd>
    </div>
    <div v-if="job.attempt_count > 1">
      <dt class="text-slate-600 dark:text-slate-300">Attempt</dt>
      <dd class="mt-0.5 font-semibold tabular-nums">{{ job.attempt_count }}</dd>
    </div>
  </dl>
</template>
