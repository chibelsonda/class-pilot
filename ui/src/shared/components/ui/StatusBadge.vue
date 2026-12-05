<script setup lang="ts">
import { computed } from 'vue';

const props = withDefaults(
  defineProps<{ tone?: 'neutral' | 'success' | 'warning' | 'danger' | 'info' }>(),
  { tone: 'neutral' },
);

const toneClass = computed(
  () =>
    ({
      neutral: 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-200',
      success: 'bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300',
      warning: 'bg-amber-50 text-amber-800 dark:bg-amber-950 dark:text-amber-300',
      danger: 'bg-red-50 text-red-700 dark:bg-red-950 dark:text-red-300',
      info: 'bg-indigo-50 text-indigo-700 dark:bg-indigo-950 dark:text-indigo-300',
    })[props.tone],
);
</script>

<template>
  <span
    class="inline-flex items-center rounded-md px-2.5 py-1 text-xs font-medium"
    :class="toneClass"
    data-ui="status-badge"
  >
    <slot />
  </span>
</template>
