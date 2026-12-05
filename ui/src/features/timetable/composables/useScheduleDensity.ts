import { computed } from 'vue';
import { useStorage } from '@vueuse/core';

export type ScheduleDensity = 'compact' | 'comfortable';

const density = useStorage<ScheduleDensity>('classpilot.schedule-density', 'compact');

export function useScheduleDensity() {
  const isCompact = computed(() => density.value === 'compact');

  return { density, isCompact };
}
