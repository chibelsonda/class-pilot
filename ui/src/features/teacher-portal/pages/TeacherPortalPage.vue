<script setup lang="ts">
import { computed, ref } from 'vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  Archive,
  CalendarClock,
  CalendarOff,
  Download,
  Gauge,
  Pencil,
  Plus,
  School,
} from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useToast } from '@/shared/composables/useToast';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { formatMinuteOfDay } from '@/shared/utils/time';
import type {
  TeacherAbsenceApiRow,
  TeacherPortalAvailabilityApiRow,
} from '@/shared/types/database';
import { useContextStore } from '@/features/settings/stores/context';
import {
  minuteToClockTime,
  personalAvailabilitySchema,
  teacherAbsenceSchema,
} from '../schemas/portal';
import {
  archiveTeacherAvailability,
  cancelTeacherAbsence,
  getTeacherPortalContext,
  listEffectiveDailySchedule,
  listPublishedSchedule,
  listTeacherAbsences,
  listTeacherAvailability,
  saveTeacherAvailability,
  submitTeacherAbsence,
} from '../services/teacherPortalService';
import { downloadTeacherProgramCsv } from '../services/teacherProgram';

const dayNames: Record<number, string> = {
  1: 'Monday',
  2: 'Tuesday',
  3: 'Wednesday',
  4: 'Thursday',
  5: 'Friday',
  6: 'Saturday',
};
const categoryLabels: Record<TeacherAbsenceApiRow['category'], string> = {
  sick: 'Sick leave',
  personal: 'Personal',
  official_business: 'Official business',
  emergency: 'Emergency',
  other: 'Other',
};

const context = useContextStore();
const queryClient = useQueryClient();
const toast = useToast();
const { requestConfirmation } = useConfirmationDialog();
const schoolUuid = computed(() => context.activeSchoolUuid);

const portal = useQuery({
  queryKey: computed(() => ['teacher-portal-context', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before opening the teacher portal.');
    return getTeacherPortalContext(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});
const termUuid = computed(() => portal.data.value?.academic_term_uuid ?? null);
const dailyDate = ref(localToday());

const dailySchedule = useQuery({
  queryKey: computed(() => ['my-effective-daily-schedule', schoolUuid.value, dailyDate.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    return listEffectiveDailySchedule(schoolUuid.value, dailyDate.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && portal.data.value)),
});

const schedule = useQuery({
  queryKey: computed(() => ['my-published-schedule', schoolUuid.value, termUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !termUuid.value) throw new Error('No active academic term is set.');
    return listPublishedSchedule(schoolUuid.value, termUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});

const availability = useQuery({
  queryKey: computed(() => ['my-teacher-availability', schoolUuid.value, termUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !termUuid.value) throw new Error('No active academic term is set.');
    return listTeacherAvailability(schoolUuid.value, termUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});

const absences = useQuery({
  queryKey: computed(() => ['my-teacher-absences', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    return listTeacherAbsences(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && portal.data.value)),
});

const entriesByDay = computed(() =>
  Object.entries(dayNames).map(([day, label]) => ({
    day: Number(day),
    label,
    entries: (schedule.data.value ?? []).filter((entry) => entry.day_of_week === Number(day)),
  })),
);
const dailyScheduleColumns = [
  { key: 'subject', label: 'Subject' },
  { key: 'class', label: 'Class' },
  { key: 'room', label: 'Room' },
  { key: 'time', label: 'Time' },
  { key: 'status', label: 'Status' },
] as const;
const availabilityColumns = [
  { key: 'day', label: 'Day' },
  { key: 'time', label: 'Time' },
  { key: 'type', label: 'Type' },
  { key: 'note', label: 'Note' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;
const absenceColumns = [
  { key: 'date', label: 'Date' },
  { key: 'category', label: 'Category' },
  { key: 'reason', label: 'Reason' },
  { key: 'status', label: 'Status' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;

const availabilityDrawerOpen = ref(false);
const editingAvailability = ref<TeacherPortalAvailabilityApiRow | null>(null);
const availabilityError = ref<string | null>(null);
const availabilityForm = useForm({
  validationSchema: toTypedSchema(personalAvailabilitySchema),
  initialValues: availabilityDefaults(),
});
const [availabilityDay] = availabilityForm.defineField('day_of_week');
const [availabilityStart] = availabilityForm.defineField('starts_at');
const [availabilityEnd] = availabilityForm.defineField('ends_at');
const [availabilityType] = availabilityForm.defineField('availability_type');
const [availabilityNote] = availabilityForm.defineField('note');

const absenceDrawerOpen = ref(false);
const absenceError = ref<string | null>(null);
const absenceForm = useForm({
  validationSchema: toTypedSchema(teacherAbsenceSchema),
  initialValues: absenceDefaults(),
});
const [absenceDate] = absenceForm.defineField('absence_date');
const [absenceCategory] = absenceForm.defineField('category');
const [absenceReason] = absenceForm.defineField('reason');

function availabilityDefaults() {
  return {
    day_of_week: 1,
    starts_at: '07:00',
    ends_at: '08:00',
    availability_type: 'preferred' as const,
    note: '',
  };
}

function localToday(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

function absenceDefaults() {
  return { absence_date: localToday(), category: 'sick' as const, reason: '' };
}

function openAvailability(window?: TeacherPortalAvailabilityApiRow): void {
  editingAvailability.value = window ?? null;
  availabilityError.value = null;
  availabilityForm.resetForm({
    values: window
      ? {
          day_of_week: window.day_of_week,
          starts_at: minuteToClockTime(window.starts_at_minute),
          ends_at: minuteToClockTime(window.ends_at_minute),
          availability_type: window.availability_type,
          note: window.note ?? '',
        }
      : availabilityDefaults(),
  });
  availabilityDrawerOpen.value = true;
}

function closeAvailability(): void {
  availabilityDrawerOpen.value = false;
  editingAvailability.value = null;
  availabilityError.value = null;
}

const saveAvailability = availabilityForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !termUuid.value) return;
  availabilityError.value = null;
  try {
    await saveTeacherAvailability(
      schoolUuid.value,
      termUuid.value,
      values,
      editingAvailability.value?.availability_uuid,
    );
    closeAvailability();
    await queryClient.invalidateQueries({ queryKey: ['my-teacher-availability'] });
    toast.success('Your availability preference was saved for future schedule generation.');
  } catch (error) {
    availabilityError.value =
      error instanceof Error ? error.message : 'The availability preference could not be saved.';
  }
});

const archiveAvailability = useMutation({
  mutationFn: async (window: TeacherPortalAvailabilityApiRow) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await archiveTeacherAvailability(schoolUuid.value, window.availability_uuid);
  },
  onSuccess: async () => {
    await queryClient.invalidateQueries({ queryKey: ['my-teacher-availability'] });
    toast.success('The availability preference was removed.');
  },
});

async function confirmArchiveAvailability(window: TeacherPortalAvailabilityApiRow): Promise<void> {
  const confirmed = await requestConfirmation({
    title: 'Remove availability preference?',
    message: 'This preference will no longer be used for future schedule generation.',
    confirmLabel: 'Remove',
    tone: 'danger',
  });
  if (confirmed) archiveAvailability.mutate(window);
}

function openAbsence(): void {
  absenceError.value = null;
  absenceForm.resetForm({ values: absenceDefaults() });
  absenceDrawerOpen.value = true;
}

function closeAbsence(): void {
  absenceDrawerOpen.value = false;
  absenceError.value = null;
}

const submitAbsence = absenceForm.handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  absenceError.value = null;
  try {
    await submitTeacherAbsence(schoolUuid.value, values);
    closeAbsence();
    await queryClient.invalidateQueries({ queryKey: ['my-teacher-absences'] });
    toast.success('Your absence report was submitted for review.');
  } catch (error) {
    absenceError.value =
      error instanceof Error ? error.message : 'The absence report could not be submitted.';
  }
});

const cancelAbsence = useMutation({
  mutationFn: async (absence: TeacherAbsenceApiRow) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await cancelTeacherAbsence(schoolUuid.value, absence.absence_uuid);
  },
  onSuccess: async () => {
    await queryClient.invalidateQueries({ queryKey: ['my-teacher-absences'] });
    toast.success('The pending absence report was cancelled.');
  },
});

async function confirmCancelAbsence(absence: TeacherAbsenceApiRow): Promise<void> {
  const confirmed = await requestConfirmation({
    title: 'Cancel absence report?',
    message: `The pending absence report for ${absence.absence_date} will be cancelled.`,
    confirmLabel: 'Cancel report',
    tone: 'danger',
  });
  if (confirmed) cancelAbsence.mutate(absence);
}

function statusTone(
  status: TeacherAbsenceApiRow['status'],
): 'success' | 'warning' | 'danger' | 'neutral' {
  if (status === 'approved') return 'success';
  if (status === 'pending') return 'warning';
  if (status === 'rejected') return 'danger';
  return 'neutral';
}

function dailyStatusTone(status: string): 'success' | 'warning' | 'danger' | 'neutral' {
  if (status === 'substitution' || status === 'room_changed') return 'warning';
  if (status === 'cancelled' || status === 'substituted_out') return 'danger';
  return 'neutral';
}

function dailyStatusLabel(status: string): string {
  const labels: Record<string, string> = {
    regular: 'Regular',
    substituted_out: 'Covered by substitute',
    substitution: 'Substitution assignment',
    room_changed: 'Room changed',
    cancelled: 'Cancelled',
  };
  return labels[status] ?? status;
}

function downloadProgram(): void {
  if (!portal.data.value || !schedule.data.value?.length) return;
  downloadTeacherProgramCsv(portal.data.value.teacher_name, schedule.data.value);
}
</script>

<template>
  <section aria-labelledby="teacher-portal-title">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Teacher workspace</p>
        <h1
          id="teacher-portal-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          My teaching program
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          View your published weekly program, manage preferences for future generation, and report
          absences without changing the published master timetable.
        </p>
      </div>
      <BaseButton v-if="schedule.data.value?.length" variant="secondary" @click="downloadProgram">
        <Download :size="17" />Download CSV
      </BaseButton>
    </div>

    <div
      v-if="portal.isLoading.value"
      class="mt-8 rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
    >
      Loading your teacher portal…
    </div>
    <AppAlert v-else-if="portal.error.value" tone="danger" class="mt-8">
      {{ portal.error.value.message }}
    </AppAlert>
    <EmptyState
      v-else-if="!portal.data.value"
      class="mt-8"
      title="Teacher account not linked"
      description="Ask a school administrator to link your member account to your teacher record from the Teachers page."
    />
    <div v-else class="mt-8 space-y-8">
      <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <div
          class="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
        >
          <School :size="19" class="text-brand-700 dark:text-brand-300" />
          <p class="mt-4 text-sm text-slate-500">Teacher</p>
          <p class="mt-1 font-bold text-slate-950 dark:text-white">
            {{ portal.data.value.teacher_name }}
          </p>
          <p class="mt-1 text-xs text-slate-500">
            {{ portal.data.value.department_name || 'No department' }}
          </p>
        </div>
        <div
          class="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
        >
          <Gauge :size="19" class="text-brand-700 dark:text-brand-300" />
          <p class="mt-4 text-sm text-slate-500">Weekly teaching load</p>
          <p class="mt-1 text-2xl font-extrabold text-slate-950 dark:text-white">
            {{ portal.data.value.weekly_minutes }} min
          </p>
          <p class="mt-1 text-xs text-slate-500">
            Limit: {{ portal.data.value.max_weekly_minutes }} min
          </p>
        </div>
        <div
          class="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
        >
          <CalendarClock :size="19" class="text-brand-700 dark:text-brand-300" />
          <p class="mt-4 text-sm text-slate-500">Published version</p>
          <p class="mt-1 text-2xl font-extrabold text-slate-950 dark:text-white">
            {{ portal.data.value.version_number ? `v${portal.data.value.version_number}` : 'None' }}
          </p>
          <p class="mt-1 text-xs text-slate-500">
            {{ portal.data.value.academic_term_name || 'No active term' }}
          </p>
        </div>
        <div
          class="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
        >
          <CalendarOff :size="19" class="text-brand-700 dark:text-brand-300" />
          <p class="mt-4 text-sm text-slate-500">Assignments</p>
          <p class="mt-1 text-2xl font-extrabold text-slate-950 dark:text-white">
            {{ portal.data.value.subject_count }} subjects
          </p>
          <p class="mt-1 text-xs text-slate-500">
            {{ portal.data.value.target_count }} classes or groups
          </p>
        </div>
      </div>

      <div>
        <div class="mb-4 flex items-center justify-between gap-4">
          <div>
            <h2 class="text-xl font-bold text-slate-950 dark:text-white">
              Published weekly schedule
            </h2>
            <p class="mt-1 text-sm text-slate-500">
              Only your assignments from the active published version are shown.
            </p>
          </div>
        </div>
        <AppAlert v-if="schedule.error.value" tone="danger">{{
          schedule.error.value.message
        }}</AppAlert>
        <div v-else-if="schedule.data.value?.length" class="grid gap-4 xl:grid-cols-3">
          <article
            v-for="day in entriesByDay.filter((item) => item.entries.length)"
            :key="day.day"
            class="overflow-hidden rounded-2xl border border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900"
          >
            <h3
              class="border-b border-slate-100 bg-slate-50 px-5 py-3 font-bold text-slate-900 dark:border-slate-800 dark:bg-slate-950 dark:text-white"
            >
              {{ day.label }}
            </h3>
            <ul class="divide-y divide-slate-100 dark:divide-slate-800">
              <li v-for="entry in day.entries" :key="entry.entry_uuid" class="px-5 py-4">
                <div class="flex items-start justify-between gap-4">
                  <div>
                    <p class="font-semibold text-slate-950 dark:text-white">
                      {{ entry.subject_code }} · {{ entry.subject_name }}
                    </p>
                    <p class="mt-1 text-sm text-slate-500">
                      {{ entry.target_name }} · {{ entry.room_name }}
                    </p>
                  </div>
                  <p
                    class="whitespace-nowrap text-sm font-medium text-brand-700 dark:text-brand-400"
                  >
                    {{ formatMinuteOfDay(entry.starts_at_minute) }}–{{
                      formatMinuteOfDay(entry.ends_at_minute)
                    }}
                  </p>
                </div>
              </li>
            </ul>
          </article>
        </div>
        <EmptyState
          v-else
          title="No published teaching program"
          description="Your school must publish the active term schedule before assignments appear here."
        />
      </div>

      <div>
        <div class="mb-4 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
          <div>
            <h2 class="text-xl font-bold text-slate-950 dark:text-white">
              Effective daily schedule
            </h2>
            <p class="mt-1 text-sm text-slate-500">
              Includes approved substitutions, cancellations, and room changes for the selected
              date.
            </p>
          </div>
          <label class="block sm:w-52">
            <span class="form-label">Schedule date</span>
            <input v-model="dailyDate" type="date" class="form-input" />
          </label>
        </div>
        <AppAlert v-if="dailySchedule.error.value" tone="danger">{{
          dailySchedule.error.value.message
        }}</AppAlert>
        <DataTable
          v-else-if="dailySchedule.data.value?.length"
          caption="Effective daily schedule"
          :columns="dailyScheduleColumns"
          :total-label="`${dailySchedule.data.value.length} assignment${dailySchedule.data.value.length === 1 ? '' : 's'}`"
        >
          <tr
            v-for="entry in dailySchedule.data.value"
            :key="`${entry.entry_uuid}-${entry.assignment_status}`"
          >
            <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
              {{ entry.subject_code }} · {{ entry.subject_name }}
              <span
                v-if="entry.assignment_status === 'substitution'"
                class="mt-1 block text-xs font-normal text-slate-500"
              >
                Covering for {{ entry.original_teacher_name }}
              </span>
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ entry.target_name }}</td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ entry.room_name }}</td>
            <td class="px-5 py-4 whitespace-nowrap text-slate-600 dark:text-slate-300">
              {{ formatMinuteOfDay(entry.starts_at_minute) }}–{{
                formatMinuteOfDay(entry.ends_at_minute)
              }}
            </td>
            <td class="px-5 py-4">
              <StatusBadge :tone="dailyStatusTone(entry.assignment_status)">
                {{ dailyStatusLabel(entry.assignment_status) }}
              </StatusBadge>
            </td>
          </tr>
        </DataTable>
        <EmptyState
          v-else
          title="No teaching assignments for this date"
          description="Choose another school day, or wait for a published schedule to become available."
        />
      </div>

      <div class="grid gap-8 xl:grid-cols-2">
        <div>
          <div class="mb-4 flex items-center justify-between gap-4">
            <div>
              <h2 class="text-xl font-bold text-slate-950 dark:text-white">
                Availability preferences
              </h2>
              <p class="mt-1 text-sm text-slate-500">
                Used by future generation only; published schedules remain unchanged.
              </p>
            </div>
            <BaseButton size="sm" @click="openAvailability()"><Plus :size="16" />Add</BaseButton>
          </div>
          <AppAlert v-if="availability.error.value" tone="danger">{{
            availability.error.value.message
          }}</AppAlert>
          <DataTable
            v-else-if="availability.data.value?.length"
            caption="Availability preferences"
            :columns="availabilityColumns"
            :total-label="`${availability.data.value.length} preference${availability.data.value.length === 1 ? '' : 's'}`"
          >
            <tr v-for="window in availability.data.value" :key="window.availability_uuid">
              <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
                {{ dayNames[window.day_of_week] }}
              </td>
              <td class="px-5 py-4 whitespace-nowrap text-slate-600 dark:text-slate-300">
                {{ formatMinuteOfDay(window.starts_at_minute) }}–{{
                  formatMinuteOfDay(window.ends_at_minute)
                }}
              </td>
              <td class="px-5 py-4 capitalize text-slate-600 dark:text-slate-300">
                {{ window.availability_type }}
              </td>
              <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ window.note || '—' }}</td>
              <td class="px-5 py-4 text-right">
                <TableActionMenu
                  :label="`Actions for ${dayNames[window.day_of_week]} availability`"
                >
                  <TableActionMenuItem
                    label="Edit"
                    :icon="Pencil"
                    @select="openAvailability(window)"
                  />
                  <TableActionMenuItem
                    label="Remove"
                    :icon="Archive"
                    tone="danger"
                    @select="confirmArchiveAvailability(window)"
                  />
                </TableActionMenu>
              </td>
            </tr>
          </DataTable>
          <EmptyState
            v-else
            title="No availability preferences"
            description="Add preferred, available, or unavailable windows for future schedule generation."
          />
        </div>

        <div>
          <div class="mb-4 flex items-center justify-between gap-4">
            <div>
              <h2 class="text-xl font-bold text-slate-950 dark:text-white">Absence reports</h2>
              <p class="mt-1 text-sm text-slate-500">
                Pending reports can be cancelled before school review.
              </p>
            </div>
            <BaseButton size="sm" @click="openAbsence"
              ><Plus :size="16" />Report absence</BaseButton
            >
          </div>
          <AppAlert v-if="absences.error.value" tone="danger">{{
            absences.error.value.message
          }}</AppAlert>
          <DataTable
            v-else-if="absences.data.value?.length"
            caption="Absence reports"
            :columns="absenceColumns"
            :total-label="`${absences.data.value.length} absence report${absences.data.value.length === 1 ? '' : 's'}`"
          >
            <tr v-for="absence in absences.data.value" :key="absence.absence_uuid">
              <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
                {{ absence.absence_date }}
              </td>
              <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
                {{ categoryLabels[absence.category] }}
              </td>
              <td class="max-w-72 px-5 py-4 text-slate-600 dark:text-slate-300">
                {{ absence.reason }}
                <span v-if="absence.review_note" class="mt-1 block text-xs">
                  Review note: {{ absence.review_note }}
                </span>
              </td>
              <td class="px-5 py-4">
                <StatusBadge :tone="statusTone(absence.status)">{{ absence.status }}</StatusBadge>
              </td>
              <td class="px-5 py-4 text-right">
                <TableActionMenu
                  v-if="absence.status === 'pending'"
                  :label="`Actions for ${absence.absence_date} absence`"
                >
                  <TableActionMenuItem
                    label="Cancel"
                    :icon="CalendarOff"
                    tone="danger"
                    @select="confirmCancelAbsence(absence)"
                  />
                </TableActionMenu>
                <span v-else class="text-slate-400">—</span>
              </td>
            </tr>
          </DataTable>
          <EmptyState
            v-else
            title="No absence reports"
            description="Future absence reports and their review status will appear here."
          />
        </div>
      </div>
    </div>

    <FormDrawer
      :open="availabilityDrawerOpen"
      :title="editingAvailability ? 'Edit availability' : 'Add availability'"
      description="This preference affects future schedule generation only."
      :close-disabled="availabilityForm.isSubmitting.value"
      @close="closeAvailability"
    >
      <form class="space-y-5" @submit="saveAvailability">
        <label class="block"
          ><span class="form-label">Day</span
          ><select
            v-model="availabilityDay"
            class="form-input"
            :aria-invalid="Boolean(availabilityForm.errors.value.day_of_week)"
          >
            <option v-for="(label, day) in dayNames" :key="day" :value="Number(day)">
              {{ label }}
            </option></select
          ><span v-if="availabilityForm.errors.value.day_of_week" class="form-error">{{
            availabilityForm.errors.value.day_of_week
          }}</span></label
        >
        <div class="grid gap-4 sm:grid-cols-2">
          <label class="block"
            ><span class="form-label">Starts</span
            ><input
              v-model="availabilityStart"
              type="time"
              step="900"
              class="form-input"
              :aria-invalid="Boolean(availabilityForm.errors.value.starts_at)"
            /><span v-if="availabilityForm.errors.value.starts_at" class="form-error">{{
              availabilityForm.errors.value.starts_at
            }}</span></label
          >
          <label class="block"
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
          ><span class="form-label">Preference</span
          ><select
            v-model="availabilityType"
            class="form-input"
            :aria-invalid="Boolean(availabilityForm.errors.value.availability_type)"
          >
            <option value="preferred">Preferred</option>
            <option value="available">Available</option>
            <option value="unavailable">Unavailable</option></select
          ><span v-if="availabilityForm.errors.value.availability_type" class="form-error">{{
            availabilityForm.errors.value.availability_type
          }}</span></label
        >
        <label class="block"
          ><span class="form-label"
            >Note <span class="font-normal text-slate-400">(optional)</span></span
          ><textarea
            v-model="availabilityNote"
            rows="4"
            class="form-input"
            :aria-invalid="Boolean(availabilityForm.errors.value.note)"
          /><span v-if="availabilityForm.errors.value.note" class="form-error">{{
            availabilityForm.errors.value.note
          }}</span></label
        >
        <AppAlert v-if="availabilityError" tone="danger">{{ availabilityError }}</AppAlert>
        <div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="availabilityForm.isSubmitting.value"
            @click="closeAvailability"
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

    <FormDrawer
      :open="absenceDrawerOpen"
      title="Report an absence"
      description="This creates a pending date-specific report for school review."
      :close-disabled="absenceForm.isSubmitting.value"
      @close="closeAbsence"
    >
      <form class="space-y-5" @submit="submitAbsence">
        <label class="block"
          ><span class="form-label">Absence date</span
          ><input
            v-model="absenceDate"
            type="date"
            :min="localToday()"
            class="form-input"
            :aria-invalid="Boolean(absenceForm.errors.value.absence_date)"
          /><span v-if="absenceForm.errors.value.absence_date" class="form-error">{{
            absenceForm.errors.value.absence_date
          }}</span></label
        >
        <label class="block"
          ><span class="form-label">Category</span
          ><select
            v-model="absenceCategory"
            class="form-input"
            :aria-invalid="Boolean(absenceForm.errors.value.category)"
          >
            <option v-for="(label, value) in categoryLabels" :key="value" :value="value">
              {{ label }}
            </option></select
          ><span v-if="absenceForm.errors.value.category" class="form-error">{{
            absenceForm.errors.value.category
          }}</span></label
        >
        <label class="block"
          ><span class="form-label">Reason</span
          ><textarea
            v-model="absenceReason"
            rows="5"
            class="form-input"
            :aria-invalid="Boolean(absenceForm.errors.value.reason)"
          /><span v-if="absenceForm.errors.value.reason" class="form-error">{{
            absenceForm.errors.value.reason
          }}</span></label
        >
        <AppAlert v-if="absenceError" tone="danger">{{ absenceError }}</AppAlert>
        <div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="absenceForm.isSubmitting.value"
            @click="closeAbsence"
            >Cancel</BaseButton
          ><BaseButton type="submit" :disabled="absenceForm.isSubmitting.value">{{
            absenceForm.isSubmitting.value ? 'Submitting…' : 'Submit for review'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>
  </section>
</template>
