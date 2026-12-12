<script setup lang="ts">
import { inject, type Component } from 'vue';
import type { RouteLocationRaw } from 'vue-router';
import { RouterLink } from 'vue-router';
import { tableActionMenuContextKey } from './tableActionMenuContext';

const props = withDefaults(
  defineProps<{
    label: string;
    accessibleLabel?: string | null;
    icon: Component;
    to?: RouteLocationRaw | null;
    disabled?: boolean;
    tone?: 'default' | 'danger';
  }>(),
  {
    to: null,
    accessibleLabel: null,
    disabled: false,
    tone: 'default',
  },
);

const emit = defineEmits<{
  select: [];
}>();

const menuContext = inject(tableActionMenuContextKey);

function itemClasses(): string[] {
  return [
    'flex w-full items-center gap-2.5 rounded-lg px-3 py-2 text-left text-sm font-normal focus-visible:outline-none',
    props.disabled ? 'cursor-not-allowed opacity-50' : 'cursor-pointer',
    props.tone === 'danger'
      ? 'text-red-700 hover:bg-red-50 focus-visible:bg-red-50 dark:text-red-300 dark:hover:bg-red-950/50 dark:focus-visible:bg-red-950/50'
      : 'text-slate-700 hover:bg-slate-100 focus-visible:bg-slate-100 dark:text-slate-200 dark:hover:bg-slate-800 dark:focus-visible:bg-slate-800',
  ];
}

function selectItem(): void {
  if (props.disabled) return;
  emit('select');
  menuContext?.close();
}
</script>

<template>
  <RouterLink
    v-if="to && !disabled"
    :to="to"
    :class="itemClasses()"
    :aria-label="accessibleLabel ?? label"
    role="menuitem"
    tabindex="-1"
    @click="selectItem"
  >
    <component :is="icon" :size="16" class="shrink-0" aria-hidden="true" />
    <span>{{ label }}</span>
  </RouterLink>
  <button
    v-else
    type="button"
    :disabled="disabled"
    :class="itemClasses()"
    :aria-label="accessibleLabel ?? label"
    :aria-disabled="disabled || undefined"
    role="menuitem"
    tabindex="-1"
    @click="selectItem"
  >
    <component :is="icon" :size="16" class="shrink-0" aria-hidden="true" />
    <span>{{ label }}</span>
  </button>
</template>
