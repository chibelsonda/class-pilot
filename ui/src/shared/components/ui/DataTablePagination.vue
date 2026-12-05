<script setup lang="ts">
import BaseButton from './BaseButton.vue';

const props = defineProps<{
  totalLabel: string;
  page: number;
  totalPages: number;
}>();

const emit = defineEmits<{
  previous: [];
  next: [];
}>();
</script>

<template>
  <div
    class="flex flex-col gap-3 border-t border-slate-100 px-5 py-4 text-sm dark:border-slate-800 sm:flex-row sm:items-center sm:justify-between"
  >
    <p class="text-slate-600 dark:text-slate-300">{{ totalLabel }}</p>
    <nav class="flex items-center gap-3" aria-label="Table pagination">
      <BaseButton
        size="sm"
        variant="secondary"
        :disabled="props.page <= 1"
        @click="emit('previous')"
      >
        Previous
      </BaseButton>
      <span class="whitespace-nowrap text-slate-700 dark:text-slate-200" aria-live="polite">
        Page {{ props.page }} of {{ props.totalPages }}
      </span>
      <BaseButton
        size="sm"
        variant="secondary"
        :disabled="props.page >= props.totalPages"
        @click="emit('next')"
      >
        Next
      </BaseButton>
    </nav>
  </div>
</template>
