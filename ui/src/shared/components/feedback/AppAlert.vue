<script setup lang="ts">
import { computed } from 'vue';
import { CheckCircle2, CircleAlert, Info, TriangleAlert } from 'lucide-vue-next';

type AppAlertTone = 'success' | 'danger' | 'warning' | 'info';

const props = withDefaults(
  defineProps<{
    tone?: AppAlertTone;
    title?: string | null;
    role?: 'alert' | 'status' | null;
  }>(),
  { tone: 'info', title: null, role: null },
);

const toneClasses: Record<AppAlertTone, { container: string; icon: string }> = {
  success: {
    container:
      'border-emerald-200/80 bg-emerald-50 text-emerald-950 dark:border-emerald-900 dark:bg-emerald-950/45 dark:text-emerald-100',
    icon: 'text-emerald-700 dark:text-emerald-300',
  },
  danger: {
    container:
      'border-red-200/80 bg-red-50 text-red-950 dark:border-red-900 dark:bg-red-950/45 dark:text-red-100',
    icon: 'text-red-700 dark:text-red-300',
  },
  warning: {
    container:
      'border-amber-200/80 bg-amber-50 text-amber-950 dark:border-amber-900 dark:bg-amber-950/45 dark:text-amber-100',
    icon: 'text-amber-700 dark:text-amber-300',
  },
  info: {
    container:
      'border-sky-200/80 bg-sky-50 text-sky-950 dark:border-sky-900 dark:bg-sky-950/45 dark:text-sky-100',
    icon: 'text-sky-700 dark:text-sky-300',
  },
};

const toneIcons = {
  success: CheckCircle2,
  danger: CircleAlert,
  warning: TriangleAlert,
  info: Info,
} as const;

const classes = computed(() => toneClasses[props.tone]);
const icon = computed(() => toneIcons[props.tone]);
const semanticRole = computed(
  () => props.role ?? (props.tone === 'danger' || props.tone === 'warning' ? 'alert' : 'status'),
);
</script>

<template>
  <div
    :role="semanticRole"
    aria-atomic="true"
    data-app-alert
    class="flex items-start gap-3 rounded-xl border px-4 py-3.5 shadow-sm"
    :class="classes.container"
    :data-tone="tone"
  >
    <component
      :is="icon"
      class="mt-0.5 shrink-0"
      :class="classes.icon"
      :size="19"
      :stroke-width="2"
      aria-hidden="true"
    />
    <div class="min-w-0 flex-1 pt-0.5">
      <p v-if="title" class="font-semibold leading-5">{{ title }}</p>
      <div class="text-sm font-normal leading-6" :class="{ 'mt-1': title }">
        <slot />
      </div>
    </div>
  </div>
</template>
