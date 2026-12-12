import { ref } from 'vue';
import { defineStore } from 'pinia';
import type { SchedulingProblem, SolverProgress, SolverResult } from '@/engine/domain/types';

export const useSchedulerStore = defineStore('scheduler', () => {
  const progress = ref<SolverProgress | null>(null);
  const latestResult = ref<SolverResult | null>(null);
  const fixtureProblem = ref<SchedulingProblem | null>(null);
  const isRunning = ref(false);

  return { progress, latestResult, isRunning, fixtureProblem };
});
