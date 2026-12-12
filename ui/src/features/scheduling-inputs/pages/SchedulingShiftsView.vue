<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useQuery } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import SchedulingInputsLayout from '../components/SchedulingInputsLayout.vue';
import { useSchedulingInputContext } from '../composables/useSchedulingInputContext';
import { Archive, Pencil, Plus } from 'lucide-vue-next';
import { listSections } from '@/features/sections/services/sectionsApi';
import { suggestBusinessCode } from '@/shared/lib/businessCode';
import type { ScheduleShiftApiRow, ScheduleTimeSlotApiRow } from '@/shared/types/database';
import {
  minuteToTime,
  shiftFormSchema,
  timeSlotFormSchema,
  type ShiftFormValues,
  type TimeSlotFormValues,
} from '../schemas/input';
import {
  archiveShift,
  archiveTimeSlot,
  listShifts,
  listTimeSlots,
  saveShift,
  saveTimeSlot,
} from '../services/schedulingInputsService';
const {
  context,
  schoolUuid,
  termUuid,
  canManage,
  toast,
  submissionError,
  confirmArchive,
  refresh,
  schoolYearUuid,
} = useSchedulingInputContext();
const drawerOpen = ref(false);
const slotDrawerOpen = ref(false);
const editingShift = ref<ScheduleShiftApiRow | null>(null);
const editingSlot = ref<ScheduleTimeSlotApiRow | null>(null);
const selectedShift = ref<ScheduleShiftApiRow | null>(null);
const shiftColumns = computed(() => [
  { key: 'name', label: 'Shift' },
  { key: 'hours', label: 'Hours' },
  { key: 'sections', label: 'Assigned sections' },
  { key: 'slots', label: 'Time slots' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);
const slotColumns = computed(() => [
  { key: 'day', label: 'Day' },
  { key: 'label', label: 'Label' },
  { key: 'time', label: 'Time' },
  { key: 'type', label: 'Type' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);
const days = [
  { value: 1, label: 'Monday' },
  { value: 2, label: 'Tuesday' },
  { value: 3, label: 'Wednesday' },
  { value: 4, label: 'Thursday' },
  { value: 5, label: 'Friday' },
  { value: 6, label: 'Saturday' },
];
const shiftsQuery = useQuery({
  queryKey: computed(() => ['schedule-shifts', schoolUuid.value, termUuid.value]),
  queryFn: () => listShifts(schoolUuid.value ?? '', termUuid.value ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});
const slotsQuery = useQuery({
  queryKey: computed(() => ['schedule-time-slots', schoolUuid.value, selectedShift.value?.uuid]),
  queryFn: () => listTimeSlots(schoolUuid.value ?? '', selectedShift.value?.uuid ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && selectedShift.value)),
});
const sectionsQuery = useQuery({
  queryKey: computed(() => ['scheduling-section-options', schoolUuid.value, schoolYearUuid.value]),
  queryFn: () =>
    listSections({
      schoolUuid: schoolUuid.value ?? '',
      schoolYearUuid: schoolYearUuid.value ?? '',
      search: '',
      page: 1,
      pageSize: 100,
    }),
  enabled: computed(() => Boolean(schoolUuid.value && schoolYearUuid.value)),
});
function shiftDefaults(): ShiftFormValues {
  return { name: '', code: '', starts_at: '07:00', ends_at: '12:00', section_uuids: [] };
}
const shiftForm = useForm({
  validationSchema: toTypedSchema(shiftFormSchema),
  initialValues: shiftDefaults(),
});
const [shiftName] = shiftForm.defineField('name');
const [shiftCode] = shiftForm.defineField('code');
const [shiftStart] = shiftForm.defineField('starts_at');
const [shiftEnd] = shiftForm.defineField('ends_at');
const [shiftSections] = shiftForm.defineField('section_uuids');
const shiftCodeWasEdited = ref(false);

watch(shiftName, (value) => {
  if (!editingShift.value && !shiftCodeWasEdited.value) {
    shiftCode.value = suggestBusinessCode(value, 30);
  }
});

function slotDefaults(): TimeSlotFormValues {
  return {
    day_of_week: 1,
    sequence: 1,
    label: 'Period 1',
    starts_at: selectedShift.value ? minuteToTime(selectedShift.value.starts_at_minute) : '07:00',
    ends_at: selectedShift.value
      ? minuteToTime(
          Math.min(selectedShift.value.starts_at_minute + 60, selectedShift.value.ends_at_minute),
        )
      : '08:00',
    slot_type: 'instructional',
  };
}
const slotForm = useForm({
  validationSchema: toTypedSchema(timeSlotFormSchema),
  initialValues: slotDefaults(),
});
const [slotDay] = slotForm.defineField('day_of_week');
const [slotSequence] = slotForm.defineField('sequence');
const [slotLabel] = slotForm.defineField('label');
const [slotStart] = slotForm.defineField('starts_at');
const [slotEnd] = slotForm.defineField('ends_at');
const [slotType] = slotForm.defineField('slot_type');

function sectionOptions() {
  return sectionsQuery.data.value?.items ?? [];
}
function dayLabel(day: number): string {
  return days.find((item) => item.value === day)?.label ?? `Day ${day}`;
}
function timeRange(start: number, end: number): string {
  return `${minuteToTime(start)}–${minuteToTime(end)}`;
}
function openShiftEdit(shift: ScheduleShiftApiRow): void {
  editingShift.value = shift;
  shiftCodeWasEdited.value = true;
  submissionError.value = null;
  shiftForm.resetForm({
    values: {
      name: shift.name,
      code: shift.code,
      starts_at: minuteToTime(shift.starts_at_minute),
      ends_at: minuteToTime(shift.ends_at_minute),
      section_uuids: shift.section_uuids,
    },
  });
  drawerOpen.value = true;
}
const submitShift = shiftForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !termUuid.value) return;
  try {
    submissionError.value = null;
    await saveShift(schoolUuid.value, termUuid.value, editingShift.value?.uuid ?? null, values);
    toast.success('Schedule shift saved.');
    closeDrawer();
    await refresh('schedule-shifts');
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The shift could not be saved.';
  }
});
function selectShift(shift: ScheduleShiftApiRow): void {
  selectedShift.value = shift;
}
function openSlot(slot: ScheduleTimeSlotApiRow | null = null): void {
  editingSlot.value = slot;
  submissionError.value = null;
  slotForm.resetForm({
    values: slot
      ? {
          day_of_week: slot.day_of_week,
          sequence: slot.sequence,
          label: slot.label,
          starts_at: minuteToTime(slot.starts_at_minute),
          ends_at: minuteToTime(slot.ends_at_minute),
          slot_type: slot.slot_type,
        }
      : slotDefaults(),
  });
  slotDrawerOpen.value = true;
}
function closeSlotDrawer(): void {
  slotDrawerOpen.value = false;
  editingSlot.value = null;
  submissionError.value = null;
}
const submitSlot = slotForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !selectedShift.value) return;
  try {
    submissionError.value = null;
    await saveTimeSlot(
      schoolUuid.value,
      selectedShift.value.uuid,
      editingSlot.value?.uuid ?? null,
      values,
    );
    toast.success('Time slot saved.');
    closeSlotDrawer();
    await refresh('schedule-time-slots', 'schedule-shifts');
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The time slot could not be saved.';
  }
});

function openCreate(): void {
  submissionError.value = null;
  editingShift.value = null;
  shiftCodeWasEdited.value = false;
  shiftForm.resetForm({ values: shiftDefaults() });
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  editingShift.value = null;
  submissionError.value = null;
}
</script>

<template>
  <SchedulingInputsLayout
    title="Shifts and time slots"
    description="Assign sections to school shifts and configure weekly periods."
    :has-term="Boolean(termUuid)"
    :is-loading="shiftsQuery.isLoading.value"
    :load-error="shiftsQuery.error.value?.message"
    :submission-error="submissionError"
  >
    <template #actions>
      <BaseButton v-if="canManage" @click="openCreate"><Plus :size="17" />Add shift</BaseButton>
    </template>
    <DataTable
      v-if="shiftsQuery.data.value?.length"
      caption="Schedule shifts"
      :columns="shiftColumns"
      :total-label="`${shiftsQuery.data.value.length} shift${shiftsQuery.data.value.length === 1 ? '' : 's'}`"
    >
      <tr v-for="shift in shiftsQuery.data.value" :key="shift.uuid">
        <td class="px-5 py-4">
          <button
            type="button"
            class="inline-flex items-center gap-2 font-semibold text-slate-950 hover:text-brand-700 dark:text-white dark:hover:text-brand-300"
            @click="selectShift(shift)"
          >
            {{ shift.name }} <StatusBadge>{{ shift.code }}</StatusBadge>
          </button>
        </td>
        <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
          {{ timeRange(shift.starts_at_minute, shift.ends_at_minute) }}
        </td>
        <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
          {{ shift.section_names.join(', ') || '—' }}
        </td>
        <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
          {{ shift.time_slot_count }}
        </td>
        <td v-if="canManage" class="px-5 py-4 text-right">
          <TableActionMenu :label="`Actions for ${shift.name}`">
            <TableActionMenuItem label="Edit" :icon="Pencil" @select="openShiftEdit(shift)" />
            <TableActionMenuItem
              label="Archive"
              :icon="Archive"
              tone="danger"
              @select="
                confirmArchive(archiveShift, shift.uuid, 'schedule-shifts', 'schedule-time-slots')
              "
            />
          </TableActionMenu>
        </td>
      </tr>
    </DataTable>
    <EmptyState
      v-else
      title="No shifts configured"
      description="Add the first shift and assign active-year sections to it."
    />

    <section
      v-if="selectedShift"
      class="mt-8 rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
      aria-labelledby="time-slots-heading"
    >
      <div class="flex items-center justify-between gap-4">
        <div>
          <h2 id="time-slots-heading" class="text-lg font-bold text-slate-950 dark:text-white">
            {{ selectedShift.name }} time slots
          </h2>
          <p class="mt-1 text-sm text-slate-500">
            Periods cannot overlap within the same shift and day.
          </p>
        </div>
        <BaseButton v-if="canManage" size="sm" @click="openSlot()"
          ><Plus :size="16" />Add time slot</BaseButton
        >
      </div>
      <DataTable
        v-if="slotsQuery.data.value?.length"
        class="mt-5"
        caption="Time slots"
        :columns="slotColumns"
        :total-label="`${slotsQuery.data.value.length} time slot${slotsQuery.data.value.length === 1 ? '' : 's'}`"
        embedded
      >
        <tr v-for="slot in slotsQuery.data.value" :key="slot.uuid">
          <td class="px-5 py-4 font-semibold text-slate-900 dark:text-white">
            {{ dayLabel(slot.day_of_week) }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ slot.label }}</td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ timeRange(slot.starts_at_minute, slot.ends_at_minute) }}
          </td>
          <td class="px-5 py-4 capitalize text-slate-600 dark:text-slate-300">
            {{ slot.slot_type }}
          </td>
          <td v-if="canManage" class="px-5 py-4 text-right">
            <TableActionMenu :label="`Actions for ${slot.label}`">
              <TableActionMenuItem label="Edit" :icon="Pencil" @select="openSlot(slot)" />
              <TableActionMenuItem
                label="Archive"
                :icon="Archive"
                tone="danger"
                @select="
                  confirmArchive(
                    archiveTimeSlot,
                    slot.uuid,
                    'schedule-shifts',
                    'schedule-time-slots',
                  )
                "
              />
            </TableActionMenu>
          </td>
        </tr>
      </DataTable>
      <p v-else class="mt-5 rounded-lg bg-slate-50 p-4 text-sm text-slate-500 dark:bg-slate-950">
        Select “Add time slot” to define instructional periods and breaks.
      </p>
    </section>

    <template #drawers>
      <FormDrawer
        :open="drawerOpen"
        :title="`${editingShift ? 'Edit' : 'Add'} shift`"
        :description="`Configuration applies to ${context.activeSchool?.academic_term_name ?? 'the active term'}.`"
        :close-disabled="shiftForm.isSubmitting.value"
        @close="closeDrawer"
      >
        <form class="space-y-5" @submit="submitShift">
          <label class="block"
            ><span class="form-label">Shift name</span
            ><input
              v-model="shiftName"
              class="form-input"
              :aria-invalid="Boolean(shiftForm.errors.value.name)"
            /><span v-if="shiftForm.errors.value.name" class="form-error">{{
              shiftForm.errors.value.name
            }}</span></label
          ><label class="block"
            ><span class="form-label"
              >Code <span class="font-normal text-slate-400">(suggested automatically)</span></span
            ><input
              v-model="shiftCode"
              class="form-input uppercase"
              placeholder="Generated from the shift name"
              :aria-invalid="Boolean(shiftForm.errors.value.code)"
              @input="shiftCodeWasEdited = true"
            /><span v-if="shiftForm.errors.value.code" class="form-error">{{
              shiftForm.errors.value.code
            }}</span></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Starts</span
              ><input
                v-model="shiftStart"
                type="time"
                step="900"
                class="form-input"
                :aria-invalid="Boolean(shiftForm.errors.value.starts_at)"
              /><span v-if="shiftForm.errors.value.starts_at" class="form-error">{{
                shiftForm.errors.value.starts_at
              }}</span></label
            ><label
              ><span class="form-label">Ends</span
              ><input
                v-model="shiftEnd"
                type="time"
                step="900"
                class="form-input"
                :aria-invalid="Boolean(shiftForm.errors.value.ends_at)"
              /><span v-if="shiftForm.errors.value.ends_at" class="form-error">{{
                shiftForm.errors.value.ends_at
              }}</span></label
            >
          </div>
          <fieldset
            class="form-control-frame rounded-lg border p-4"
            :aria-invalid="Boolean(shiftForm.errors.value.section_uuids)"
            :class="
              shiftForm.errors.value.section_uuids ? 'border-red-500 ring-4 ring-red-500/15' : ''
            "
          >
            <legend class="px-1 text-sm font-normal text-slate-700 dark:text-slate-300">
              Assigned sections
            </legend>
            <div class="mt-2 grid gap-3 sm:grid-cols-2">
              <label
                v-for="section in sectionOptions()"
                :key="section.uuid"
                class="flex items-center gap-2 text-sm"
                ><input
                  v-model="shiftSections"
                  type="checkbox"
                  :value="section.uuid"
                  class="size-4 rounded border-slate-300 text-brand-700"
                  :aria-invalid="Boolean(shiftForm.errors.value.section_uuids)"
                />{{ section.name }}</label
              >
            </div>
            <span v-if="shiftForm.errors.value.section_uuids" class="form-error">{{
              shiftForm.errors.value.section_uuids
            }}</span>
          </fieldset>
          <div v-if="submissionError" class="form-error" role="alert">{{ submissionError }}</div>
          <div class="form-drawer-actions pt-3">
            <BaseButton
              variant="secondary"
              :disabled="shiftForm.isSubmitting.value"
              @click="closeDrawer"
              >Cancel</BaseButton
            ><BaseButton type="submit" :disabled="shiftForm.isSubmitting.value">{{
              shiftForm.isSubmitting.value
                ? editingShift
                  ? 'Updating…'
                  : 'Saving…'
                : editingShift
                  ? 'Update'
                  : 'Save'
            }}</BaseButton>
          </div>
        </form>
      </FormDrawer>
      <FormDrawer
        :open="slotDrawerOpen"
        :title="`${editingSlot ? 'Edit' : 'Add'} time slot`"
        :description="
          selectedShift
            ? `${selectedShift.name} · ${timeRange(selectedShift.starts_at_minute, selectedShift.ends_at_minute)}`
            : undefined
        "
        :close-disabled="slotForm.isSubmitting.value"
        @close="closeSlotDrawer"
        ><form class="space-y-5" @submit="submitSlot">
          <label class="block"
            ><span class="form-label">Day</span
            ><select
              v-model="slotDay"
              class="form-input"
              :aria-invalid="Boolean(slotForm.errors.value.day_of_week)"
            >
              <option v-for="day in days" :key="day.value" :value="day.value">
                {{ day.label }}
              </option>
            </select></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Sequence</span
              ><input
                v-model="slotSequence"
                type="number"
                min="1"
                max="40"
                class="form-input"
                :aria-invalid="Boolean(slotForm.errors.value.sequence)" /></label
            ><label
              ><span class="form-label">Slot type</span
              ><select
                v-model="slotType"
                class="form-input"
                :aria-invalid="Boolean(slotForm.errors.value.slot_type)"
              >
                <option value="instructional">Instructional</option>
                <option value="break">Break</option>
                <option value="reserved">Reserved</option>
              </select></label
            >
          </div>
          <label class="block"
            ><span class="form-label">Label</span
            ><input
              v-model="slotLabel"
              class="form-input"
              :aria-invalid="Boolean(slotForm.errors.value.label)"
            /><span v-if="slotForm.errors.value.label" class="form-error">{{
              slotForm.errors.value.label
            }}</span></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Starts</span
              ><input
                v-model="slotStart"
                type="time"
                step="900"
                class="form-input"
                :aria-invalid="Boolean(slotForm.errors.value.starts_at)" /></label
            ><label
              ><span class="form-label">Ends</span
              ><input
                v-model="slotEnd"
                type="time"
                step="900"
                class="form-input"
                :aria-invalid="Boolean(slotForm.errors.value.ends_at)"
              /><span v-if="slotForm.errors.value.ends_at" class="form-error">{{
                slotForm.errors.value.ends_at
              }}</span></label
            >
          </div>
          <div v-if="submissionError" class="form-error" role="alert">{{ submissionError }}</div>
          <div class="form-drawer-actions pt-3">
            <BaseButton
              variant="secondary"
              :disabled="slotForm.isSubmitting.value"
              @click="closeSlotDrawer"
              >Cancel</BaseButton
            ><BaseButton type="submit" :disabled="slotForm.isSubmitting.value">{{
              slotForm.isSubmitting.value
                ? editingSlot
                  ? 'Updating…'
                  : 'Saving…'
                : editingSlot
                  ? 'Update'
                  : 'Save'
            }}</BaseButton>
          </div>
        </form></FormDrawer
      >
    </template>
  </SchedulingInputsLayout>
</template>
