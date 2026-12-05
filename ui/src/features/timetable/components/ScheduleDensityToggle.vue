<script setup lang="ts">
import { LayoutGrid, Rows3 } from 'lucide-vue-next';
import type { ScheduleDensity } from '../composables/useScheduleDensity';

defineProps<{ modelValue: ScheduleDensity }>();
const emit = defineEmits<{ 'update:modelValue': [value: ScheduleDensity] }>();
</script>

<template>
  <div
    class="inline-flex items-center rounded-lg border border-slate-200 bg-white p-1 dark:border-slate-700 dark:bg-slate-900"
    role="group"
    aria-label="Schedule density"
  >
    <button
      type="button"
      class="inline-flex items-center gap-1.5 rounded-md px-2.5 py-1.5 text-xs font-semibold transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600"
      :class="
        modelValue === 'compact'
          ? 'bg-brand-50 text-brand-800 dark:bg-brand-950/60 dark:text-brand-200'
          : 'text-slate-600 hover:bg-slate-50 dark:text-slate-300 dark:hover:bg-slate-800'
      "
      :aria-pressed="modelValue === 'compact'"
      aria-label="Compact view, uniform card size"
      @click="emit('update:modelValue', 'compact')"
    >
      <LayoutGrid :size="14" aria-hidden="true" />
      <span class="hidden sm:inline">Compact</span>
    </button>
    <button
      type="button"
      class="inline-flex items-center gap-1.5 rounded-md px-2.5 py-1.5 text-xs font-semibold transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600"
      :class="
        modelValue === 'comfortable'
          ? 'bg-brand-50 text-brand-800 dark:bg-brand-950/60 dark:text-brand-200'
          : 'text-slate-600 hover:bg-slate-50 dark:text-slate-300 dark:hover:bg-slate-800'
      "
      :aria-pressed="modelValue === 'comfortable'"
      aria-label="Comfortable view, one schedule per line"
      @click="emit('update:modelValue', 'comfortable')"
    >
      <Rows3 :size="14" aria-hidden="true" />
      <span class="hidden sm:inline">Comfortable</span>
    </button>
  </div>
</template>
