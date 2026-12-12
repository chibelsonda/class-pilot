<script setup lang="ts">
import { computed, ref } from 'vue';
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
import { Archive, ChevronRight, Pencil, Plus } from 'lucide-vue-next';
import { listTeachers } from '@/features/teachers/services/teachersService';
import type { TeacherAvailabilityApiRow } from '@/shared/types/database';
import {
  availabilityFormSchema,
  minuteToTime,
  type AvailabilityFormValues,
} from '../schemas/input';
import {
  archiveAvailability,
  listAvailability,
  saveAvailability,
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
} = useSchedulingInputContext();
const drawerOpen = ref(false);
const editingAvailability = ref<TeacherAvailabilityApiRow | null>(null);
const expandedAvailabilityTeachers = ref<string[]>([]);
const availabilityColumns = computed(() => [
  { key: 'teacher', label: 'Teacher' },
  { key: 'day', label: 'Day' },
  { key: 'time', label: 'Time' },
  { key: 'type', label: 'Window type' },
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
const availabilityQuery = useQuery({
  queryKey: computed(() => ['teacher-availability', schoolUuid.value, termUuid.value]),
  queryFn: () => listAvailability(schoolUuid.value ?? '', termUuid.value ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});
interface AvailabilityTeacherGroup {
  teacherUuid: string;
  teacherName: string;
  windows: TeacherAvailabilityApiRow[];
}
const availabilityGroups = computed<AvailabilityTeacherGroup[]>(() => {
  const groups = new Map<string, AvailabilityTeacherGroup>();
  for (const window of availabilityQuery.data.value ?? []) {
    const group = groups.get(window.teacher_uuid);
    if (group) {
      group.windows.push(window);
    } else {
      groups.set(window.teacher_uuid, {
        teacherUuid: window.teacher_uuid,
        teacherName: window.teacher_name,
        windows: [window],
      });
    }
  }
  return [...groups.values()].map((group) => ({
    ...group,
    windows: [...group.windows].sort(
      (left, right) =>
        left.day_of_week - right.day_of_week ||
        left.starts_at_minute - right.starts_at_minute ||
        left.ends_at_minute - right.ends_at_minute,
    ),
  }));
});
const teachersQuery = useQuery({
  queryKey: computed(() => ['scheduling-teacher-options', schoolUuid.value]),
  queryFn: () => listTeachers({ school_uuid: schoolUuid.value ?? '', page: 1, page_size: 100 }),
  enabled: computed(() => Boolean(schoolUuid.value)),
});
function availabilityDefaults(): AvailabilityFormValues {
  return {
    teacher_uuid: '',
    day_of_week: 1,
    starts_at: '07:00',
    ends_at: '16:00',
    availability_type: 'available',
    note: '',
  };
}
const availabilityForm = useForm({
  validationSchema: toTypedSchema(availabilityFormSchema),
  initialValues: availabilityDefaults(),
});
const [availabilityTeacher] = availabilityForm.defineField('teacher_uuid');
const [availabilityDay] = availabilityForm.defineField('day_of_week');
const [availabilityStart] = availabilityForm.defineField('starts_at');
const [availabilityEnd] = availabilityForm.defineField('ends_at');
const [availabilityType] = availabilityForm.defineField('availability_type');
const [availabilityNote] = availabilityForm.defineField('note');

function dayLabel(day: number): string {
  return days.find((item) => item.value === day)?.label ?? `Day ${day}`;
}
function timeRange(start: number, end: number): string {
  return `${minuteToTime(start)}–${minuteToTime(end)}`;
}
function isAvailabilityExpanded(teacherUuid: string): boolean {
  return expandedAvailabilityTeachers.value.includes(teacherUuid);
}
function toggleAvailability(teacherUuid: string): void {
  expandedAvailabilityTeachers.value = isAvailabilityExpanded(teacherUuid)
    ? expandedAvailabilityTeachers.value.filter((uuid) => uuid !== teacherUuid)
    : [...expandedAvailabilityTeachers.value, teacherUuid];
}
function availabilityGroupSummary(group: AvailabilityTeacherGroup): string {
  const counts = group.windows.reduce(
    (result, window) => {
      result[window.availability_type] += 1;
      return result;
    },
    { available: 0, unavailable: 0, preferred: 0 },
  );
  const typeSummary = (['available', 'preferred', 'unavailable'] as const)
    .filter((type) => counts[type] > 0)
    .map((type) => `${counts[type]} ${type}`)
    .join(' · ');
  return `${group.windows.length} window${group.windows.length === 1 ? '' : 's'} · ${typeSummary}`;
}
function availabilityTone(
  type: TeacherAvailabilityApiRow['availability_type'],
): 'success' | 'danger' | 'info' {
  if (type === 'available') return 'success';
  if (type === 'unavailable') return 'danger';
  return 'info';
}
function openAvailabilityEdit(window: TeacherAvailabilityApiRow): void {
  editingAvailability.value = window;
  submissionError.value = null;
  availabilityForm.resetForm({
    values: {
      teacher_uuid: window.teacher_uuid,
      day_of_week: window.day_of_week,
      starts_at: minuteToTime(window.starts_at_minute),
      ends_at: minuteToTime(window.ends_at_minute),
      availability_type: window.availability_type,
      note: window.note ?? '',
    },
  });
  drawerOpen.value = true;
}
const submitAvailability = availabilityForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !termUuid.value) return;
  try {
    submissionError.value = null;
    await saveAvailability(
      schoolUuid.value,
      termUuid.value,
      editingAvailability.value?.uuid ?? null,
      values,
    );
    toast.success('Teacher availability saved.');
    closeDrawer();
    await refresh('teacher-availability');
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The availability window could not be saved.';
  }
});

function openCreate(): void {
  submissionError.value = null;
  editingAvailability.value = null;
  availabilityForm.resetForm({ values: availabilityDefaults() });
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  editingAvailability.value = null;
  submissionError.value = null;
}
</script>

<template>
  <SchedulingInputsLayout
    title="Teacher availability"
    description="Define availability and preferred teaching windows for the active term."
    :has-term="Boolean(termUuid)"
    :is-loading="availabilityQuery.isLoading.value"
    :load-error="availabilityQuery.error.value?.message"
    :submission-error="submissionError"
  >
    <template #actions>
      <BaseButton v-if="canManage" @click="openCreate"
        ><Plus :size="17" />Add availability window</BaseButton
      >
    </template>
    <DataTable
      v-if="availabilityQuery.data.value?.length"
      caption="Teacher availability"
      :columns="availabilityColumns"
      :total-label="`${availabilityGroups.length} teacher${availabilityGroups.length === 1 ? '' : 's'} · ${availabilityQuery.data.value.length} availability window${availabilityQuery.data.value.length === 1 ? '' : 's'}`"
    >
      <template v-for="group in availabilityGroups" :key="group.teacherUuid">
        <tr class="bg-slate-50/70 dark:bg-slate-950/40">
          <th scope="row" class="px-5 py-4 text-left">
            <button
              type="button"
              class="flex min-w-0 items-center gap-2 rounded-md font-semibold text-slate-950 hover:text-brand-700 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 dark:text-white dark:hover:text-brand-300"
              :aria-expanded="isAvailabilityExpanded(group.teacherUuid)"
              :aria-label="`${isAvailabilityExpanded(group.teacherUuid) ? 'Hide' : 'Show'} availability for ${group.teacherName}`"
              @click="toggleAvailability(group.teacherUuid)"
            >
              <ChevronRight
                :size="17"
                class="shrink-0 transition-transform motion-reduce:transition-none"
                :class="{ 'rotate-90': isAvailabilityExpanded(group.teacherUuid) }"
                aria-hidden="true"
              />
              <span class="truncate">{{ group.teacherName }}</span>
            </button>
          </th>
          <td
            :colspan="canManage ? 4 : 3"
            class="px-5 py-4 text-sm text-slate-600 dark:text-slate-300"
          >
            {{ availabilityGroupSummary(group) }}
          </td>
        </tr>
        <template v-if="isAvailabilityExpanded(group.teacherUuid)">
          <tr v-for="window in group.windows" :key="window.uuid">
            <td class="px-5 py-4 pl-11 text-xs font-medium text-slate-500 dark:text-slate-400">
              <span class="sr-only">{{ group.teacherName }} </span>Window
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ dayLabel(window.day_of_week) }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ timeRange(window.starts_at_minute, window.ends_at_minute) }}
            </td>
            <td class="px-5 py-4">
              <StatusBadge :tone="availabilityTone(window.availability_type)" class="capitalize">
                {{ window.availability_type }}
              </StatusBadge>
            </td>
            <td v-if="canManage" class="px-5 py-4 text-right">
              <TableActionMenu
                :label="`Actions for ${window.teacher_name} ${dayLabel(window.day_of_week)} availability`"
              >
                <TableActionMenuItem
                  label="Edit"
                  :icon="Pencil"
                  @select="openAvailabilityEdit(window)"
                />
                <TableActionMenuItem
                  label="Archive"
                  :icon="Archive"
                  tone="danger"
                  @select="confirmArchive(archiveAvailability, window.uuid, 'teacher-availability')"
                />
              </TableActionMenu>
            </td>
          </tr>
        </template>
      </template>
    </DataTable>
    <EmptyState
      v-else
      title="No teacher availability configured"
      description="Add availability windows for teachers with assignments in the active term."
    />

    <template #drawers>
      <FormDrawer
        :open="drawerOpen"
        :title="`${editingAvailability ? 'Edit' : 'Add'} availability window`"
        :description="`Configuration applies to ${context.activeSchool?.academic_term_name ?? 'the active term'}.`"
        :close-disabled="availabilityForm.isSubmitting.value"
        @close="closeDrawer"
      >
        <form class="space-y-5" @submit="submitAvailability">
          <label class="block"
            ><span class="form-label">Teacher</span
            ><select
              v-model="availabilityTeacher"
              class="form-input"
              :aria-invalid="Boolean(availabilityForm.errors.value.teacher_uuid)"
            >
              <option value="" disabled>Select a teacher</option>
              <option
                v-for="teacher in teachersQuery.data.value?.teachers ?? []"
                :key="teacher.uuid"
                :value="teacher.uuid"
              >
                {{ teacher.last_name }}, {{ teacher.first_name }}
              </option></select
            ><span v-if="availabilityForm.errors.value.teacher_uuid" class="form-error">{{
              availabilityForm.errors.value.teacher_uuid
            }}</span></label
          ><label class="block"
            ><span class="form-label">Day</span
            ><select
              v-model="availabilityDay"
              class="form-input"
              :aria-invalid="Boolean(availabilityForm.errors.value.day_of_week)"
            >
              <option v-for="day in days" :key="day.value" :value="day.value">
                {{ day.label }}
              </option></select
            ><span v-if="availabilityForm.errors.value.day_of_week" class="form-error">{{
              availabilityForm.errors.value.day_of_week
            }}</span></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Starts</span
              ><input
                v-model="availabilityStart"
                type="time"
                step="900"
                class="form-input"
                :aria-invalid="Boolean(availabilityForm.errors.value.starts_at)" /></label
            ><label
              ><span class="form-label">Ends</span
              ><input
                v-model="availabilityEnd"
                type="time"
                step="900"
                class="form-input"
                :aria-invalid="Boolean(availabilityForm.errors.value.ends_at)"
              /><span v-if="availabilityForm.errors.value.ends_at" class="form-error">{{
                availabilityForm.errors.value.ends_at
              }}</span></label
            >
          </div>
          <label class="block"
            ><span class="form-label">Window type</span
            ><select
              v-model="availabilityType"
              class="form-input"
              :aria-invalid="Boolean(availabilityForm.errors.value.availability_type)"
            >
              <option value="available">Available</option>
              <option value="preferred">Preferred</option>
              <option value="unavailable">Unavailable</option>
            </select></label
          ><label class="block"
            ><span class="form-label"
              >Note <span class="font-normal text-slate-400">(optional)</span></span
            ><textarea
              v-model="availabilityNote"
              rows="3"
              class="form-input"
              :aria-invalid="Boolean(availabilityForm.errors.value.note)"
            />
          </label>
          <div v-if="submissionError" class="form-error" role="alert">{{ submissionError }}</div>
          <div class="form-drawer-actions pt-3">
            <BaseButton
              variant="secondary"
              :disabled="availabilityForm.isSubmitting.value"
              @click="closeDrawer"
              >Cancel</BaseButton
            ><BaseButton type="submit" :disabled="availabilityForm.isSubmitting.value">{{
              availabilityForm.isSubmitting.value
                ? editingAvailability
                  ? 'Updating…'
                  : 'Saving…'
                : editingAvailability
                  ? 'Update'
                  : 'Save'
            }}</BaseButton>
          </div>
        </form>
      </FormDrawer>
    </template>
  </SchedulingInputsLayout>
</template>
