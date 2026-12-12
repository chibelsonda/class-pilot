<script setup lang="ts">
defineProps<{
  title: string;
  description: string;
  hasTerm: boolean;
  isLoading: boolean;
  loadError?: string | undefined;
  submissionError?: string | null;
}>();
</script>

<template>
  <section aria-labelledby="scheduling-input-title">
    <header class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <h1 id="scheduling-input-title" class="text-3xl font-bold text-slate-950 dark:text-white">
          {{ title }}
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          {{ description }}
        </p>
      </div>
      <div v-if="hasTerm" class="flex flex-wrap gap-2"><slot name="actions" /></div>
    </header>
    <p
      v-if="!hasTerm"
      class="mt-8 rounded-xl border border-amber-200 bg-amber-50 p-5 text-sm text-amber-900"
      role="alert"
    >
      Activate an academic term before configuring scheduling inputs.
    </p>
    <p
      v-if="submissionError"
      class="mt-6 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
      role="alert"
    >
      {{ submissionError }}
    </p>
    <div v-if="hasTerm" class="mt-8">
      <p
        v-if="isLoading"
        role="status"
        class="rounded-xl border border-slate-200 bg-white p-8 text-sm text-slate-600 dark:border-slate-800 dark:bg-slate-900 dark:text-slate-300"
      >
        Loading {{ title.toLowerCase() }}…
      </p>
      <p
        v-else-if="loadError"
        class="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700"
        role="alert"
      >
        {{ loadError }}
      </p>
      <slot v-else />
    </div>
    <slot name="drawers" />
  </section>
</template>
