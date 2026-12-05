<script setup lang="ts">
import { computed, ref } from 'vue';
import { formatMinuteOfDay } from '@/shared/utils/time';
import ScheduleEntryCard from './ScheduleEntryCard.vue';
import type { ScheduleEntryDisplay } from '../lib/scheduleEntry';
import { subjectColorFor } from '../lib/subjectColor';
import {
  buildTimetableTimelineBounds,
  buildTimetableTimelineLabels,
  buildTimetableTimelineLayouts,
  buildTimetableTimelineSlots,
  TIMELINE_PIXELS_PER_MINUTE,
  TIMELINE_VISUAL_INTERVAL_MINUTES,
  type TimetableTimelineLayout,
  type TimetableTimelineSlotPosition,
} from '../lib/timetableTimeline';
import type { TimetableGridEntry } from '../lib/timetableGrid';

interface TimelineDay {
  value: number;
  label: string;
}

const props = withDefaults(
  defineProps<{
    entries: readonly ScheduleEntryDisplay[];
    days: readonly TimelineDay[];
    configuredSlots?: readonly TimetableGridEntry[];
    subjectColorByUuid: ReadonlyMap<string, string>;
    teacherPhotoUrlFor: (teacherUuid: string) => string | null | undefined;
    canEdit: boolean;
    compact?: boolean;
    blockingEntryUuids?: readonly string[];
    blockingReasonFor?: (entryUuid: string) => string | null;
    ariaLabel: string;
  }>(),
  {
    configuredSlots: () => [],
    compact: false,
    blockingEntryUuids: () => [],
    blockingReasonFor: () => null,
  },
);

const emit = defineEmits<{
  move: [entry: ScheduleEntryDisplay];
  swap: [entry: ScheduleEntryDisplay];
}>();

const scrollRegion = ref<HTMLElement | null>(null);
const isDragging = ref(false);
const dragState = ref<{
  pointerId: number;
  startX: number;
  startY: number;
  startScrollLeft: number;
  startScrollTop: number;
} | null>(null);

function isInteractiveTarget(target: EventTarget | null): boolean {
  return (
    target instanceof Element &&
    Boolean(
      target.closest('button, a, input, select, textarea, [role="button"], .schedule-entry-card'),
    )
  );
}

function startScrollDrag(event: PointerEvent): void {
  const region = scrollRegion.value;
  if (
    !region ||
    event.pointerType === 'touch' ||
    event.button !== 0 ||
    isInteractiveTarget(event.target)
  ) {
    return;
  }

  dragState.value = {
    pointerId: event.pointerId,
    startX: event.clientX,
    startY: event.clientY,
    startScrollLeft: region.scrollLeft,
    startScrollTop: region.scrollTop,
  };
  region.setPointerCapture(event.pointerId);
}

function updateScrollDrag(event: PointerEvent): void {
  const region = scrollRegion.value;
  const state = dragState.value;
  if (!region || !state || state.pointerId !== event.pointerId) return;

  const deltaX = event.clientX - state.startX;
  const deltaY = event.clientY - state.startY;
  if (!isDragging.value && Math.max(Math.abs(deltaX), Math.abs(deltaY)) < 4) return;

  isDragging.value = true;
  region.scrollLeft = state.startScrollLeft - deltaX;
  region.scrollTop = state.startScrollTop - deltaY;
  event.preventDefault();
}

function endScrollDrag(event: PointerEvent): void {
  const region = scrollRegion.value;
  const state = dragState.value;
  if (!region || !state || state.pointerId !== event.pointerId) return;

  if (region.hasPointerCapture(event.pointerId)) region.releasePointerCapture(event.pointerId);
  dragState.value = null;
  isDragging.value = false;
}

const bounds = computed(() => buildTimetableTimelineBounds(props.entries, props.configuredSlots));
const labels = computed(() => buildTimetableTimelineLabels(bounds.value));
const layoutsByDay = computed(
  () =>
    new Map(
      props.days.map((day) => [day.value, buildTimetableTimelineLayouts(props.entries, day.value)]),
    ),
);
/**
 * The timeline scale is intentionally compact, but a card still needs enough
 * room for its top-aligned avatar, subject/section and teacher/room line. Keep
 * a minimum card height so those details are never clipped when a 45-minute
 * (or shorter) interval is rendered.
 */
function cardHeightForDuration(durationMinutes: number): number {
  const minimumHeight = props.compact ? 128 : 144;
  return Math.max(minimumHeight, durationMinutes * TIMELINE_PIXELS_PER_MINUTE - 8);
}

const timelineSlots = computed<TimetableTimelineSlotPosition[]>(() =>
  buildTimetableTimelineSlots(
    bounds.value,
    [...layoutsByDay.value.values()].flat().map((layout) => ({
      topMinutes: layout.topMinutes,
      durationMinutes: layout.durationMinutes,
    })),
    props.compact ? 128 : 144,
  ),
);

const timelineHeight = computed(() => {
  const lastSlot = timelineSlots.value.at(-1);
  // Keep the end boundary tied to the final allocated slot. A fixed minimum
  // here would move the final time label below the last card's bottom edge.
  return lastSlot ? lastSlot.top + lastSlot.height : 360;
});
const timelineStyle = computed<Record<string, string>>(() => ({
  '--timeline-height': `${timelineHeight.value}px`,
  '--timeline-columns': props.days
    .map((day) => `minmax(${dayColumnWidth(day.value)}px, 1fr)`)
    .join(' '),
  '--timeline-min-width': `${80 + props.days.reduce((total, day) => total + dayColumnWidth(day.value), 0)}px`,
}));

function layoutsForDay(day: number): TimetableTimelineLayout<ScheduleEntryDisplay>[] {
  return layoutsByDay.value.get(day) ?? [];
}

function dayColumnWidth(day: number): number {
  const minimumLaneWidth = props.compact ? 112 : 124;
  const laneCount = layoutsForDay(day)[0]?.laneCount ?? 1;
  return Math.max(260, laneCount * minimumLaneWidth);
}

function timelineOffsetForMinute(minute: number): number {
  if (minute <= bounds.value.startsAtMinute) return 0;
  if (minute >= bounds.value.endsAtMinute) return timelineHeight.value;

  const slotIndex = Math.min(
    timelineSlots.value.length - 1,
    Math.floor((minute - bounds.value.startsAtMinute) / TIMELINE_VISUAL_INTERVAL_MINUTES),
  );
  const slot = timelineSlots.value[slotIndex];
  if (!slot) return 0;

  const fraction =
    (minute - slot.minute) /
    Math.min(TIMELINE_VISUAL_INTERVAL_MINUTES, bounds.value.endsAtMinute - slot.minute);
  return slot.top + slot.height * fraction;
}

function labelStyle(minute: number): Record<string, string> {
  return { top: `${timelineOffsetForMinute(minute)}px` };
}

function guideStyle(slot: TimetableTimelineSlotPosition): Record<string, string> {
  return { top: `${slot.top}px`, height: `${slot.height}px` };
}

function entryStyle(layout: TimetableTimelineLayout<ScheduleEntryDisplay>): Record<string, string> {
  const cardHeight = cardHeightForDuration(layout.durationMinutes);
  const laneWidth = 100 / Math.max(1, layout.laneCount);
  return {
    top: `${timelineOffsetForMinute(layout.topMinutes)}px`,
    height: `${cardHeight}px`,
    left: `calc(${layout.lane * laneWidth}% + 4px)`,
    width: `calc(${laneWidth}% - 8px)`,
  };
}

function isBlocking(entryUuid: string): boolean {
  return props.blockingEntryUuids.includes(entryUuid);
}
</script>

<template>
  <div
    ref="scrollRegion"
    class="timetable-timeline-region isolate max-h-[70vh] overflow-auto overscroll-contain rounded-xl border border-slate-200 bg-white shadow-panel outline-none focus-visible:ring-2 focus-visible:ring-brand-500 focus-visible:ring-offset-2 dark:border-slate-800 dark:bg-slate-900 dark:focus-visible:ring-offset-slate-950"
    :class="isDragging ? 'cursor-grabbing select-none' : 'cursor-grab'"
    role="region"
    tabindex="0"
    :aria-label="ariaLabel"
    @pointerdown="startScrollDrag"
    @pointermove="updateScrollDrag"
    @pointerup="endScrollDrag"
    @pointercancel="endScrollDrag"
  >
    <div
      class="timetable-timeline-grid min-w-[1120px]"
      role="grid"
      :aria-label="ariaLabel"
      :style="timelineStyle"
    >
      <div class="timetable-timeline-header" role="row">
        <div class="timetable-timeline-time-header" role="columnheader">Time</div>
        <div
          v-for="day in days"
          :key="day.value"
          class="timetable-timeline-day-header"
          role="columnheader"
        >
          {{ day.label }}
        </div>
      </div>

      <div class="timetable-timeline-body" role="row">
        <div class="timetable-timeline-axis" role="rowheader" aria-label="Time scale">
          <span
            v-for="label in labels"
            :key="label.minute"
            class="timetable-timeline-label"
            :class="{
              'timetable-timeline-label--first': label.offsetPercent === 0,
              'timetable-timeline-label--last': label.offsetPercent === 100,
            }"
            :style="labelStyle(label.minute)"
          >
            {{ formatMinuteOfDay(label.minute) }}
          </span>
        </div>

        <div
          v-for="day in days"
          :key="day.value"
          class="timetable-timeline-day"
          role="gridcell"
          :aria-label="`${day.label} schedule`"
        >
          <div class="timetable-timeline-day-track">
            <div class="timetable-timeline-guides" aria-hidden="true">
              <span v-for="slot in timelineSlots" :key="slot.minute" :style="guideStyle(slot)" />
            </div>
            <ScheduleEntryCard
              v-for="layout in layoutsForDay(day.value)"
              :key="layout.entry.entry_uuid"
              :entry="layout.entry"
              :can-edit="canEdit"
              :compact="compact"
              :style="entryStyle(layout)"
              :subject-color="subjectColorFor(layout.entry.subject_uuid, subjectColorByUuid)"
              :blocking="isBlocking(layout.entry.entry_uuid)"
              :blocking-reason="blockingReasonFor(layout.entry.entry_uuid)"
              :teacher-photo-url="teacherPhotoUrlFor(layout.entry.teacher_uuid)"
              class="timetable-timeline-entry"
              @move="emit('move', $event)"
              @swap="emit('swap', $event)"
            />
          </div>
          <span v-if="!layoutsForDay(day.value).length" class="sr-only">No meetings</span>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.timetable-timeline-grid {
  --timeline-border: #dce2ea;
  --timeline-axis-surface: #f8fafc;
  width: 100%;
  min-width: var(--timeline-min-width);
  color: #172033;
}

.timetable-timeline-header,
.timetable-timeline-body {
  display: grid;
  grid-template-columns: 5rem var(--timeline-columns);
}

.timetable-timeline-header {
  position: sticky;
  top: 0;
  z-index: 30;
}

.timetable-timeline-time-header,
.timetable-timeline-day-header {
  border-bottom: 1px solid var(--timeline-border);
  background: #f8fafc;
  padding: 0.75rem;
  font-size: 0.75rem;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.timetable-timeline-time-header {
  position: sticky;
  left: 0;
  z-index: 40;
  border-right: 1px solid var(--timeline-border);
  text-align: center;
  color: #475569;
}

.timetable-timeline-day-header {
  border-right: 1px solid var(--timeline-border);
  text-align: center;
  color: #172033;
}

.timetable-timeline-body {
  min-height: var(--timeline-height);
}

.timetable-timeline-axis {
  position: sticky;
  left: 0;
  z-index: 20;
  height: var(--timeline-height);
  border-right: 1px solid var(--timeline-border);
  background: var(--timeline-axis-surface);
}

.timetable-timeline-label {
  position: absolute;
  right: 0;
  left: 0;
  transform: translateY(-50%);
  color: #334155;
  font-size: 0.6875rem;
  font-weight: 700;
  text-align: center;
  white-space: nowrap;
}

.timetable-timeline-label--first {
  transform: translateY(0);
}

.timetable-timeline-label--last {
  transform: translateY(-100%);
}

.timetable-timeline-day {
  position: relative;
  height: var(--timeline-height);
  overflow: hidden;
  overflow-y: hidden;
  min-width: 0;
  border-right: 1px solid var(--timeline-border);
}

.timetable-timeline-day-track {
  position: relative;
  height: 100%;
  min-width: 100%;
}

.timetable-timeline-guides {
  position: absolute;
  inset: 0;
  pointer-events: none;
}

.timetable-timeline-guides > span {
  position: absolute;
  left: 0;
  right: 0;
  border-top: 1px solid #edf0f4;
}

.timetable-timeline-entry {
  position: absolute !important;
  z-index: 1;
  overflow: hidden;
}

:global(.dark) .timetable-timeline-grid {
  --timeline-border: #273449;
  --timeline-axis-surface: #111827;
  color: #f8fafc;
}

:global(.dark) .timetable-timeline-time-header,
:global(.dark) .timetable-timeline-day-header {
  background: #111827;
}

:global(.dark) .timetable-timeline-time-header,
:global(.dark) .timetable-timeline-label {
  color: #cbd5e1;
}

:global(.dark) .timetable-timeline-day-header {
  color: #f8fafc;
}

:global(.dark) .timetable-timeline-guides {
  color: #1e293b;
}

:global(.dark) .timetable-timeline-guides > span {
  border-top-color: #1e293b;
}
</style>
