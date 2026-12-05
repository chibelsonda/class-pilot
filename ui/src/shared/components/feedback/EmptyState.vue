<script setup lang="ts">
import { DatabaseZap } from 'lucide-vue-next';

defineProps<{ title: string; description: string }>();
</script>

<template>
  <div
    class="rounded-2xl border border-dashed border-slate-300 bg-white/70 px-6 py-12 text-center dark:border-slate-700 dark:bg-slate-900/70"
  >
    <DatabaseZap
      class="mx-auto mb-4 text-brand-700 dark:text-brand-300"
      :size="23"
      aria-hidden="true"
    />
    <h2 class="text-base font-semibold text-slate-900 dark:text-white">{{ title }}</h2>
    <p class="mx-auto mt-2 max-w-lg text-sm leading-6 text-slate-600 dark:text-slate-400">
      {{ description }}
    </p>
    <div v-if="$slots.default" class="mt-5"><slot /></div>
  </div>
</template>
