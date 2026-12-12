<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, ref, useId } from 'vue';
import { CircleAlert, Clock3, MapPin, UserRound, X } from 'lucide-vue-next';
import TeacherAvatar from '@/shared/components/ui/TeacherAvatar.vue';
import type { ScheduleEntryDisplay } from '../lib/scheduleEntry';
import { safeSubjectColor } from '../lib/subjectColor';
import { formatMinuteOfDay } from '@/shared/utils/time';

defineOptions({ inheritAttrs: false });

const props = withDefaults(
  defineProps<{
    entry: ScheduleEntryDisplay;
    teacherPhotoUrl?: string | null;
    subjectColor: string;
  }>(),
  { teacherPhotoUrl: null },
);

const trigger = ref<HTMLButtonElement | null>(null);
const panel = ref<HTMLElement | null>(null);
const isOpen = ref(false);
const panelStyle = ref<Record<string, string>>({ left: '8px', top: '8px' });
const panelId = `schedule-entry-details-${useId()}`;
const panelColor = computed(() => safeSubjectColor(props.subjectColor));

function updatePosition(): void {
  const rect = trigger.value?.getBoundingClientRect();
  if (!rect) return;

  const margin = 8;
  const width = Math.min(320, window.innerWidth - margin * 2);
  const left = Math.min(Math.max(margin, rect.left), window.innerWidth - width - margin);
  const estimatedHeight = 220;
  const openAbove = rect.bottom + estimatedHeight > window.innerHeight - margin;
  const top = openAbove
    ? Math.max(margin, rect.top - estimatedHeight - margin)
    : rect.bottom + margin;

  panelStyle.value = {
    left: `${left}px`,
    top: `${top}px`,
    maxWidth: `${width}px`,
  };
}

function removeListeners(): void {
  window.removeEventListener('resize', updatePosition);
  window.removeEventListener('scroll', updatePosition, true);
  document.removeEventListener('pointerdown', onDocumentPointerDown);
}

function closeDetails(restoreFocus = false): void {
  isOpen.value = false;
  removeListeners();
  if (restoreFocus) {
    void nextTick(() => trigger.value?.focus({ preventScroll: true }));
  }
}

async function openDetails(): Promise<void> {
  if (isOpen.value) return;
  updatePosition();
  isOpen.value = true;
  window.addEventListener('resize', updatePosition);
  window.addEventListener('scroll', updatePosition, true);
  document.addEventListener('pointerdown', onDocumentPointerDown);
  await nextTick();
  panel.value?.focus({ preventScroll: true });
}

defineExpose({ open: openDetails, close: closeDetails });

function toggleDetails(): void {
  if (isOpen.value) closeDetails();
  else void openDetails();
}

function onDocumentPointerDown(event: PointerEvent): void {
  const target = event.target;
  if (!(target instanceof Node)) return;
  if (trigger.value?.contains(target) || panel.value?.contains(target)) return;
  closeDetails();
}

function dayLabel(day: number): string {
  return (
    ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'][day] ??
    `Day ${day}`
  );
}

onBeforeUnmount(removeListeners);
</script>

<template>
  <button
    ref="trigger"
    v-bind="$attrs"
    type="button"
    :aria-controls="isOpen ? panelId : undefined"
    :aria-expanded="isOpen"
    :aria-label="`View details for ${entry.subject_name} and ${entry.target_name}`"
    class="min-w-0 appearance-none border-0 bg-transparent p-0 text-left focus-visible:z-10 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-1 focus-visible:outline-brand-600"
    @click="toggleDetails"
    @keydown.esc="closeDetails(true)"
  >
    <slot />
  </button>

  <Teleport to="body">
    <Transition
      enter="transition duration-100 motion-reduce:transition-none"
      enter-from="scale-95 opacity-0"
      enter-to="scale-100 opacity-100"
      leave="transition duration-75 motion-reduce:transition-none"
      leave-from="scale-100 opacity-100"
      leave-to="scale-95 opacity-0"
    >
      <section
        v-if="isOpen"
        :id="panelId"
        ref="panel"
        :style="panelStyle"
        class="fixed z-[65] w-[20rem] rounded-xl border border-slate-200 bg-white p-4 text-slate-900 shadow-xl outline-none dark:border-slate-700 dark:bg-slate-900 dark:text-white"
        role="dialog"
        :aria-label="`${entry.subject_name} schedule details`"
        tabindex="-1"
        @keydown.esc.stop="closeDetails(true)"
      >
        <div class="flex items-start justify-between gap-3">
          <div class="flex min-w-0 items-center gap-3">
            <TeacherAvatar :name="entry.teacher_name" :src="teacherPhotoUrl" size="sm" />
            <div class="min-w-0">
              <p class="truncate text-sm font-bold">{{ entry.subject_code }}</p>
              <p class="truncate text-xs font-medium text-slate-700 dark:text-slate-200">
                {{ entry.subject_name }}
              </p>
              <p class="truncate text-xs text-slate-600 dark:text-slate-300">
                {{ entry.target_name }}
              </p>
            </div>
          </div>
          <button
            type="button"
            class="rounded-md p-1 text-slate-500 hover:bg-slate-100 hover:text-slate-900 focus-visible:outline focus-visible:outline-2 focus-visible:outline-brand-600 dark:hover:bg-slate-800 dark:hover:text-white"
            aria-label="Close schedule details"
            @click="closeDetails(true)"
          >
            <X :size="16" aria-hidden="true" />
          </button>
        </div>
        <dl class="mt-4 grid gap-2 text-xs">
          <div class="flex items-center gap-2">
            <Clock3 :size="14" class="shrink-0 text-slate-500" aria-hidden="true" />
            <dt class="sr-only">Time</dt>
            <dd>
              {{ dayLabel(entry.day_of_week) }}, {{ formatMinuteOfDay(entry.starts_at_minute) }}–{{
                formatMinuteOfDay(entry.ends_at_minute)
              }}
            </dd>
          </div>
          <div class="flex items-center gap-2">
            <UserRound :size="14" class="shrink-0 text-slate-500" aria-hidden="true" />
            <dt class="sr-only">Teacher</dt>
            <dd>{{ entry.teacher_name }}</dd>
          </div>
          <div class="flex items-center gap-2">
            <MapPin :size="14" class="shrink-0 text-slate-500" aria-hidden="true" />
            <dt class="sr-only">Room</dt>
            <dd>{{ entry.room_name }}</dd>
          </div>
          <div
            v-if="entry.is_locked"
            class="flex items-center gap-2 text-amber-700 dark:text-amber-300"
          >
            <CircleAlert :size="14" class="shrink-0" aria-hidden="true" />
            <dt class="sr-only">Status</dt>
            <dd>Locked schedule entry</dd>
          </div>
        </dl>
        <div
          class="mt-4 h-1 rounded-full"
          :style="{ backgroundColor: panelColor }"
          aria-hidden="true"
        />
      </section>
    </Transition>
  </Teleport>
</template>
