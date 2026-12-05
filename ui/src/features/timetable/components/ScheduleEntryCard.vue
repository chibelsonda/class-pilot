<script setup lang="ts">
import { computed, ref } from 'vue';
import { ArrowRightLeft, CircleAlert, Pencil } from 'lucide-vue-next';
import TeacherAvatar from '@/shared/components/ui/TeacherAvatar.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import type { ScheduleEntryDisplay } from '../lib/scheduleEntry';
import ScheduleEntryDetailsPopover from './ScheduleEntryDetailsPopover.vue';
import { safeSubjectColor } from '../lib/subjectColor';

const props = withDefaults(
  defineProps<{
    entry: ScheduleEntryDisplay;
    canEdit: boolean;
    subjectColor: string;
    blocking: boolean;
    blockingReason?: string | null;
    teacherPhotoUrl?: string | null;
    compact?: boolean;
  }>(),
  { blockingReason: null, teacherPhotoUrl: null, compact: false },
);

const cardStyle = computed<Record<string, string>>(() => ({
  '--subject-color': safeSubjectColor(props.subjectColor),
}));

const blockingLabel = computed(() => props.blockingReason ?? 'Blocking conflict');

const emit = defineEmits<{
  move: [entry: ScheduleEntryDisplay];
  swap: [entry: ScheduleEntryDisplay];
}>();

const detailsPopover = ref<{ open: () => Promise<void> } | null>(null);

function openDetailsFromCard(): void {
  void detailsPopover.value?.open();
}
</script>

<template>
  <article
    class="schedule-entry-card cursor-pointer rounded-md border p-1 shadow-sm transition-[box-shadow,background-color,border-color] motion-reduce:transition-none"
    :style="cardStyle"
    :class="[
      compact ? 'schedule-entry-card--compact' : '',
      blocking
        ? '!border-red-500 !bg-red-50 ring-2 ring-red-500 ring-offset-2 dark:!border-red-400 dark:!bg-red-950/60 dark:ring-red-400 dark:ring-offset-slate-900'
        : '',
    ]"
    :aria-label="
      blocking ? `${blockingLabel}: ${entry.subject_name} for ${entry.target_name}` : undefined
    "
    @click="openDetailsFromCard"
  >
    <div
      v-if="blocking"
      class="mb-1.5 inline-flex self-center items-center gap-1 rounded-md bg-red-700 px-1.5 py-0.5 text-[9px] font-extrabold uppercase tracking-wide text-white dark:bg-red-300 dark:text-red-950"
    >
      <CircleAlert :size="11" aria-hidden="true" />{{ blockingLabel }}
    </div>
    <div
      data-test="schedule-entry-main"
      class="flex w-full min-w-0 flex-col items-center gap-y-0.5 text-center"
    >
      <TeacherAvatar
        data-test="schedule-entry-teacher-avatar"
        :name="entry.teacher_name"
        :src="teacherPhotoUrl"
        size="md"
        class="shrink-0"
      />
      <ScheduleEntryDetailsPopover
        ref="detailsPopover"
        :entry="entry"
        :teacher-photo-url="teacherPhotoUrl"
        :subject-color="subjectColor"
        data-test="schedule-entry-subject-details"
        class="w-full min-w-0 max-w-full px-4 text-center"
        @click.stop
      >
        <p
          data-test="schedule-entry-subject-code"
          class="schedule-entry-card__text-clamp text-xs font-semibold leading-[1.35] text-slate-950 dark:text-slate-50"
        >
          {{ entry.subject_code }}
        </p>
        <p
          data-test="schedule-entry-section"
          class="schedule-entry-card__text-clamp text-xs font-medium leading-[1.35] text-slate-700 dark:text-slate-200"
        >
          {{ entry.target_name }}
        </p>
      </ScheduleEntryDetailsPopover>
      <p
        data-test="schedule-entry-teacher-details"
        class="schedule-entry-card__text-clamp w-full min-w-0 max-w-full px-1 text-center text-xs font-medium leading-[1.35] text-slate-700 dark:text-slate-200"
      >
        {{ entry.teacher_name }} <span aria-hidden="true">·</span> {{ entry.room_name }}
      </p>
      <span
        v-if="entry.is_locked"
        class="absolute right-0 top-0 text-[10px] font-medium uppercase tracking-wide opacity-70"
        >Locked</span
      >
      <div
        v-else-if="canEdit"
        data-test="schedule-entry-actions"
        class="absolute right-0 top-0 shrink-0"
        @click.stop
      >
        <TableActionMenu
          :label="`Actions for ${entry.subject_name} for ${entry.target_name}`"
          :compact="compact"
        >
          <TableActionMenuItem label="Move" :icon="Pencil" @select="emit('move', entry)" />
          <TableActionMenuItem label="Swap" :icon="ArrowRightLeft" @select="emit('swap', entry)" />
        </TableActionMenu>
      </div>
    </div>
  </article>
</template>

<style scoped>
.schedule-entry-card {
  container-type: inline-size;
  display: flex;
  flex-direction: column;
  justify-content: center;
  position: relative;
  overflow-wrap: anywhere;
  min-width: 0;
  border-width: 1px;
  border-left-width: 1px;
  border-color: color-mix(in srgb, var(--subject-color) 48%, #cbd5e1);
  background-color: color-mix(in srgb, var(--subject-color) 10%, #ffffff);
  color: #0f172a;
}

.schedule-entry-card__text-clamp {
  display: -webkit-box;
  overflow: hidden;
  overflow-wrap: anywhere;
  -webkit-box-orient: vertical;
  -webkit-line-clamp: 2;
}

.schedule-entry-card--compact {
  padding: 0.125rem;
}

.schedule-entry-card--compact [data-test='schedule-entry-main'] {
  gap: 0.125rem;
}

.schedule-entry-card--compact [data-test='schedule-entry-subject-details'],
.schedule-entry-card--compact [data-test='schedule-entry-subject-code'],
.schedule-entry-card--compact [data-test='schedule-entry-section'],
.schedule-entry-card--compact [data-test='schedule-entry-teacher-details'] {
  font-size: 0.75rem;
  line-height: 1.3;
}

.schedule-entry-card--compact [data-test='schedule-entry-teacher-details'] {
  font-size: 0.6875rem;
  line-height: 1.3;
}

.schedule-entry-card [data-test='schedule-entry-actions'] {
  top: 0.125rem;
  right: 0.125rem;
  z-index: 1;
}

:global(.dark) .schedule-entry-card {
  border-color: color-mix(in srgb, var(--subject-color) 60%, #475569);
  background-color: color-mix(in srgb, var(--subject-color) 20%, #0f172a);
  color: #f8fafc;
}
</style>
