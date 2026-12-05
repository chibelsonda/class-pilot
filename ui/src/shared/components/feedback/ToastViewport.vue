<script setup lang="ts">
import { CheckCircle2, CircleAlert, Info, TriangleAlert, X } from 'lucide-vue-next';
import { useToast, type ToastTone } from '@/shared/composables/useToast';

const toast = useToast();

const toneClasses: Record<ToastTone, { container: string; icon: string }> = {
  success: {
    container:
      'border-emerald-300 bg-emerald-50 text-emerald-950 dark:border-emerald-800 dark:bg-emerald-950 dark:text-emerald-100',
    icon: 'text-emerald-700 dark:text-emerald-300',
  },
  info: {
    container:
      'border-sky-300 bg-sky-50 text-sky-950 dark:border-sky-800 dark:bg-sky-950 dark:text-sky-100',
    icon: 'text-sky-700 dark:text-sky-300',
  },
  warning: {
    container:
      'border-amber-300 bg-amber-50 text-amber-950 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-100',
    icon: 'text-amber-700 dark:text-amber-300',
  },
  danger: {
    container:
      'border-red-300 bg-red-50 text-red-950 dark:border-red-800 dark:bg-red-950 dark:text-red-100',
    icon: 'text-red-700 dark:text-red-300',
  },
};

const toneIcons = {
  success: CheckCircle2,
  info: Info,
  warning: TriangleAlert,
  danger: CircleAlert,
} as const;
</script>

<template>
  <TransitionGroup
    tag="ol"
    aria-label="Notifications"
    class="toast-viewport pointer-events-none fixed inset-x-4 z-[70] flex flex-col items-center gap-3"
    enter-active-class="transition duration-200 ease-out"
    enter-from-class="-translate-y-2 opacity-0"
    enter-to-class="translate-y-0 opacity-100"
    leave-active-class="transition duration-150 ease-in"
    leave-from-class="translate-y-0 opacity-100"
    leave-to-class="-translate-y-2 opacity-0"
    move-class="transition-transform duration-200"
  >
    <li
      v-for="item in toast.toasts.value"
      :key="item.id"
      :role="item.tone === 'danger' || item.tone === 'warning' ? 'alert' : 'status'"
      aria-atomic="true"
      class="pointer-events-auto flex w-full max-w-lg items-start gap-3 rounded-xl border px-4 py-3.5 shadow-2xl"
      :class="toneClasses[item.tone].container"
      @mouseenter="toast.pause(item.id)"
      @mouseleave="toast.resume(item.id)"
      @focusin="toast.pause(item.id)"
      @focusout="toast.resume(item.id)"
    >
      <component
        :is="toneIcons[item.tone]"
        :size="19"
        :stroke-width="2"
        class="mt-0.5 shrink-0"
        :class="toneClasses[item.tone].icon"
        aria-hidden="true"
      />
      <div class="min-w-0 flex-1">
        <p v-if="item.title" class="font-semibold leading-5">{{ item.title }}</p>
        <p class="text-sm leading-6" :class="{ 'mt-0.5': item.title }">{{ item.message }}</p>
      </div>
      <button
        type="button"
        class="-mr-1 shrink-0 rounded-md p-1 opacity-70 hover:bg-black/5 hover:opacity-100 dark:hover:bg-white/10"
        :aria-label="`Dismiss notification: ${item.message}`"
        @click="toast.remove(item.id)"
      >
        <X :size="17" aria-hidden="true" />
      </button>
    </li>
  </TransitionGroup>
</template>

<style scoped>
.toast-viewport {
  top: max(1rem, env(safe-area-inset-top));
}
</style>
