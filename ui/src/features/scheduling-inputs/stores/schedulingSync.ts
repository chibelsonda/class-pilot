import { ref } from 'vue';
import { defineStore } from 'pinia';
import type { SchedulingInputChange } from '../services/schedulingRealtime';

export const useSchedulingSyncStore = defineStore('scheduling-sync', () => {
  const latestChange = ref<SchedulingInputChange | null>(null);
  const connectionError = ref<string | null>(null);

  function recordChange(change: SchedulingInputChange): void {
    latestChange.value = change;
    connectionError.value = null;
  }

  function recordConnectionError(message: string): void {
    connectionError.value = message;
  }

  function clear(): void {
    latestChange.value = null;
    connectionError.value = null;
  }

  return { latestChange, connectionError, recordChange, recordConnectionError, clear };
});
