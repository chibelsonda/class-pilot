<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { CalendarPlus, CheckCircle2, ClipboardCheck, UserRoundCheck } from 'lucide-vue-next';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useToast } from '@/shared/composables/useToast';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import type {
  ManagedTeacherAbsenceApiRow,
  RoomApiRow,
  ScheduleExceptionApiRow,
} from '@/shared/types/database';
import { formatMinuteOfDay } from '@/shared/utils/time';
import { listRooms } from '@/features/rooms/services/roomsApi';
import { useContextStore } from '@/features/settings/stores/context';
import { absenceReviewSchema, scheduleExceptionSchema } from '../schemas/substitution';
import {
  listPublishedEntriesForDate,
  listScheduleExceptions,
  listTeacherAbsencesForReview,
  recommendSubstituteTeachers,
  reviewScheduleException,
  reviewTeacherAbsence,
  saveScheduleException,
} from '../services/substitutionsService';

type ReviewTarget =
  | { kind: 'absence'; item: ManagedTeacherAbsenceApiRow }
  | { kind: 'exception'; item: ScheduleExceptionApiRow };

const context = useContextStore();
const queryClient = useQueryClient();
const toast = useToast();
const schoolUuid = computed(() => context.activeSchoolUuid);
const absenceColumns = [
  { key: 'teacher', label: 'Teacher' },
  { key: 'date', label: 'Date' },
  { key: 'category', label: 'Category' },
  { key: 'reason', label: 'Reason' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;
const recentAbsenceColumns = [
  { key: 'teacher', label: 'Teacher' },
  { key: 'date', label: 'Date' },
  { key: 'status', label: 'Status' },
] as const;
const exceptionColumns = [
  { key: 'class', label: 'Class' },
  { key: 'occurrence', label: 'Occurrence' },
  { key: 'type', label: 'Type' },
  { key: 'replacement', label: 'Replacement or reason' },
  { key: 'status', label: 'Status' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;

function localToday(): string {
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

const absences = useQuery({
  queryKey: computed(() => ['managed-teacher-absences', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    return listTeacherAbsencesForReview(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const exceptions = useQuery({
  queryKey: computed(() => ['schedule-exceptions', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    return listScheduleExceptions(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const rooms = useQuery({
  queryKey: computed(() => ['substitution-rooms', schoolUuid.value]),
  queryFn: async () => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    const page = await listRooms({
      schoolUuid: schoolUuid.value,
      schoolYearUuid: null,
      search: '',
      page: 1,
      pageSize: 100,
    });
    return page.items.filter((item: RoomApiRow) => item.is_active);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const pendingAbsences = computed(() =>
  (absences.data.value ?? []).filter((absence) => absence.status === 'pending'),
);
const recentAbsences = computed(() =>
  (absences.data.value ?? []).filter((absence) => absence.status !== 'pending').slice(0, 8),
);

const reviewDrawerOpen = ref(false);
const reviewTarget = ref<ReviewTarget | null>(null);
const reviewError = ref<string | null>(null);
const reviewForm = useForm({
  validationSchema: toTypedSchema(absenceReviewSchema),
  initialValues: { decision: 'approved' as const, review_note: '' },
});
const [reviewDecision] = reviewForm.defineField('decision');
const [reviewNote] = reviewForm.defineField('review_note');

function openReview(target: ReviewTarget): void {
  reviewTarget.value = target;
  reviewError.value = null;
  reviewForm.resetForm({ values: { decision: 'approved', review_note: '' } });
  reviewDrawerOpen.value = true;
}

function closeReview(): void {
  reviewDrawerOpen.value = false;
  reviewTarget.value = null;
  reviewError.value = null;
}

const submitReview = reviewForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !reviewTarget.value) return;
  reviewError.value = null;
  try {
    if (reviewTarget.value.kind === 'absence') {
      await reviewTeacherAbsence(schoolUuid.value, reviewTarget.value.item.absence_uuid, values);
    } else {
      await reviewScheduleException(
        schoolUuid.value,
        reviewTarget.value.item.exception_uuid,
        values,
      );
    }
    closeReview();
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['managed-teacher-absences'] }),
      queryClient.invalidateQueries({ queryKey: ['schedule-exceptions'] }),
    ]);
    toast.success(
      values.decision === 'approved' ? 'The request was approved.' : 'The request was rejected.',
    );
  } catch (error) {
    reviewError.value = error instanceof Error ? error.message : 'The review could not be saved.';
  }
});

const exceptionDrawerOpen = ref(false);
const exceptionError = ref<string | null>(null);
const exceptionForm = useForm({
  validationSchema: toTypedSchema(scheduleExceptionSchema),
  initialValues: exceptionDefaults(),
});
const [exceptionDate] = exceptionForm.defineField('occurrence_date');
const [exceptionType] = exceptionForm.defineField('exception_type');
const [entryUuid] = exceptionForm.defineField('entry_uuid');
const [absenceUuid] = exceptionForm.defineField('absence_uuid');
const [substituteTeacherUuid] = exceptionForm.defineField('substitute_teacher_uuid');
const [replacementRoomUuid] = exceptionForm.defineField('replacement_room_uuid');
const [exceptionReason] = exceptionForm.defineField('reason');

function exceptionDefaults() {
  return {
    occurrence_date: localToday(),
    exception_type: 'substitution' as const,
    entry_uuid: '',
    absence_uuid: '',
    substitute_teacher_uuid: '',
    replacement_room_uuid: '',
    reason: '',
  };
}

const datedEntries = useQuery({
  queryKey: computed(() => ['published-entries-for-date', schoolUuid.value, exceptionDate.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    return listPublishedEntriesForDate(schoolUuid.value, exceptionDate.value);
  },
  enabled: computed(() =>
    Boolean(exceptionDrawerOpen.value && schoolUuid.value && exceptionDate.value),
  ),
});

const selectedEntry = computed(() =>
  (datedEntries.data.value ?? []).find((entry) => entry.entry_uuid === entryUuid.value),
);

const recommendations = useQuery({
  queryKey: computed(() => [
    'substitute-recommendations',
    schoolUuid.value,
    entryUuid.value,
    exceptionDate.value,
  ]),
  queryFn: () => {
    if (!schoolUuid.value || !entryUuid.value) throw new Error('Select a meeting first.');
    return recommendSubstituteTeachers(schoolUuid.value, entryUuid.value, exceptionDate.value);
  },
  enabled: computed(() =>
    Boolean(
      exceptionDrawerOpen.value &&
      exceptionType.value === 'substitution' &&
      schoolUuid.value &&
      entryUuid.value,
    ),
  ),
});

watch(selectedEntry, (entry) => {
  absenceUuid.value = entry?.approved_absence_uuid ?? '';
  substituteTeacherUuid.value = '';
});

function openException(): void {
  exceptionError.value = null;
  exceptionForm.resetForm({ values: exceptionDefaults() });
  exceptionDrawerOpen.value = true;
}

function closeException(): void {
  exceptionDrawerOpen.value = false;
  exceptionError.value = null;
}

function resetDependentExceptionFields(): void {
  entryUuid.value = '';
  absenceUuid.value = '';
  substituteTeacherUuid.value = '';
  replacementRoomUuid.value = '';
}

const submitException = exceptionForm.handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  exceptionError.value = null;
  try {
    await saveScheduleException(schoolUuid.value, values);
    closeException();
    await queryClient.invalidateQueries({ queryKey: ['schedule-exceptions'] });
    toast.success('The date-specific schedule exception was submitted for approval.');
  } catch (error) {
    exceptionError.value =
      error instanceof Error ? error.message : 'The exception could not be saved.';
  }
});

function statusTone(status: string): 'success' | 'warning' | 'danger' | 'neutral' {
  if (status === 'approved') return 'success';
  if (status === 'pending') return 'warning';
  if (status === 'rejected') return 'danger';
  return 'neutral';
}

function typeLabel(type: ScheduleExceptionApiRow['exception_type']): string {
  return type === 'room_change'
    ? 'Room change'
    : type === 'substitution'
      ? 'Substitution'
      : 'Cancellation';
}
</script>

<template>
  <section aria-labelledby="substitutions-title">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Daily operations</p>
        <h1
          id="substitutions-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Absences and substitutions
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Review teacher absences and manage approved, date-specific changes without editing the
          published timetable.
        </p>
      </div>
      <BaseButton @click="openException"><CalendarPlus :size="17" />Create exception</BaseButton>
    </div>

    <div class="mt-8 grid gap-5 sm:grid-cols-3">
      <div
        class="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
      >
        <ClipboardCheck :size="19" class="text-brand-700 dark:text-brand-300" />
        <p class="mt-4 text-sm text-slate-500">Pending absences</p>
        <p class="mt-1 text-3xl font-extrabold text-slate-950 dark:text-white">
          {{ pendingAbsences.length }}
        </p>
      </div>
      <div
        class="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
      >
        <UserRoundCheck :size="19" class="text-brand-700 dark:text-brand-300" />
        <p class="mt-4 text-sm text-slate-500">Open exceptions</p>
        <p class="mt-1 text-3xl font-extrabold text-slate-950 dark:text-white">
          {{ (exceptions.data.value ?? []).filter((item) => item.status === 'pending').length }}
        </p>
      </div>
      <div
        class="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"
      >
        <CheckCircle2 :size="19" class="text-brand-700 dark:text-brand-300" />
        <p class="mt-4 text-sm text-slate-500">Approved exceptions</p>
        <p class="mt-1 text-3xl font-extrabold text-slate-950 dark:text-white">
          {{ (exceptions.data.value ?? []).filter((item) => item.status === 'approved').length }}
        </p>
      </div>
    </div>

    <div class="mt-8 grid gap-8 xl:grid-cols-2">
      <div>
        <h2 class="text-xl font-bold text-slate-950 dark:text-white">Absence review</h2>
        <p class="mt-1 text-sm text-slate-500">Approve an absence before assigning a substitute.</p>
        <AppAlert v-if="absences.error.value" tone="danger" class="mt-4">{{
          absences.error.value.message
        }}</AppAlert>
        <DataTable
          v-else-if="pendingAbsences.length"
          class="mt-4"
          caption="Pending teacher absences"
          :columns="absenceColumns"
          :total-label="`${pendingAbsences.length} pending absence${pendingAbsences.length === 1 ? '' : 's'}`"
        >
          <tr v-for="absence in pendingAbsences" :key="absence.absence_uuid">
            <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
              {{ absence.teacher_name }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ absence.absence_date }}</td>
            <td class="px-5 py-4 capitalize text-slate-600 dark:text-slate-300">
              {{ absence.category.replace('_', ' ') }}
            </td>
            <td class="max-w-72 px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ absence.reason }}
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu :label="`Actions for ${absence.teacher_name} absence`">
                <TableActionMenuItem
                  label="Review"
                  :icon="ClipboardCheck"
                  @select="openReview({ kind: 'absence', item: absence })"
                />
              </TableActionMenu>
            </td>
          </tr>
        </DataTable>
        <EmptyState
          v-else
          class="mt-4"
          title="No pending absences"
          description="New teacher absence reports will appear here for review."
        />

        <div v-if="recentAbsences.length" class="mt-6">
          <h3 class="text-sm font-medium uppercase tracking-wide text-slate-500">
            Recently reviewed
          </h3>
          <DataTable
            class="mt-3"
            caption="Recently reviewed absences"
            :columns="recentAbsenceColumns"
            :total-label="`${recentAbsences.length} reviewed absence${recentAbsences.length === 1 ? '' : 's'}`"
          >
            <tr v-for="absence in recentAbsences" :key="absence.absence_uuid">
              <td class="px-5 py-4 font-semibold text-slate-900 dark:text-white">
                {{ absence.teacher_name }}
              </td>
              <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
                {{ absence.absence_date }}
              </td>
              <td class="px-5 py-4">
                <StatusBadge :tone="statusTone(absence.status)">{{ absence.status }}</StatusBadge>
              </td>
            </tr>
          </DataTable>
        </div>
      </div>

      <div>
        <h2 class="text-xl font-bold text-slate-950 dark:text-white">Schedule exceptions</h2>
        <p class="mt-1 text-sm text-slate-500">
          Substitutions, room changes, and cancellations are scoped to one date.
        </p>
        <AppAlert v-if="exceptions.error.value" tone="danger" class="mt-4">{{
          exceptions.error.value.message
        }}</AppAlert>
        <DataTable
          v-else-if="exceptions.data.value?.length"
          class="mt-4"
          caption="Schedule exceptions"
          :columns="exceptionColumns"
          :total-label="`${exceptions.data.value.length} schedule exception${exceptions.data.value.length === 1 ? '' : 's'}`"
        >
          <tr v-for="item in exceptions.data.value" :key="item.exception_uuid">
            <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
              {{ item.subject_name }} · {{ item.target_name }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ item.occurrence_date }} · {{ formatMinuteOfDay(item.starts_at_minute) }}–{{
                formatMinuteOfDay(item.ends_at_minute)
              }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ typeLabel(item.exception_type) }}
            </td>
            <td class="max-w-72 px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ item.substitute_teacher_name || item.replacement_room_name || item.reason }}
            </td>
            <td class="px-5 py-4">
              <StatusBadge :tone="statusTone(item.status)">{{ item.status }}</StatusBadge>
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu
                v-if="item.status === 'pending'"
                :label="`Actions for ${item.subject_name} exception`"
              >
                <TableActionMenuItem
                  label="Review"
                  :icon="ClipboardCheck"
                  @select="openReview({ kind: 'exception', item })"
                />
              </TableActionMenu>
              <span v-else class="text-slate-400">—</span>
            </td>
          </tr>
        </DataTable>
        <EmptyState
          v-else
          class="mt-4"
          title="No schedule exceptions"
          description="Create a date-specific exception after a published schedule is available."
        />
      </div>
    </div>

    <FormDrawer
      :open="reviewDrawerOpen"
      :title="reviewTarget?.kind === 'absence' ? 'Review absence' : 'Review schedule exception'"
      description="Approval decisions are audited and apply only to the selected school."
      :close-disabled="reviewForm.isSubmitting.value"
      @close="closeReview"
    >
      <form class="space-y-5" @submit="submitReview">
        <label class="block"
          ><span class="form-label">Decision</span
          ><select
            v-model="reviewDecision"
            class="form-input"
            :aria-invalid="Boolean(reviewForm.errors.value.decision)"
          >
            <option value="approved">Approve</option>
            <option value="rejected">Reject</option></select
          ><span v-if="reviewForm.errors.value.decision" class="form-error">{{
            reviewForm.errors.value.decision
          }}</span></label
        >
        <label class="block"
          ><span class="form-label"
            >Review note
            <span class="font-normal text-slate-400">(required for rejection)</span></span
          ><textarea
            v-model="reviewNote"
            rows="5"
            class="form-input"
            :aria-invalid="Boolean(reviewForm.errors.value.review_note)"
          /><span v-if="reviewForm.errors.value.review_note" class="form-error">{{
            reviewForm.errors.value.review_note
          }}</span></label
        >
        <AppAlert v-if="reviewError" tone="danger">{{ reviewError }}</AppAlert>
        <div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="reviewForm.isSubmitting.value"
            @click="closeReview"
            >Cancel</BaseButton
          ><BaseButton type="submit" :disabled="reviewForm.isSubmitting.value">{{
            reviewForm.isSubmitting.value ? 'Saving…' : 'Save decision'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>

    <FormDrawer
      :open="exceptionDrawerOpen"
      title="Create schedule exception"
      description="The published timetable remains immutable; this change applies to one occurrence only."
      :close-disabled="exceptionForm.isSubmitting.value"
      @close="closeException"
    >
      <form class="space-y-5" @submit="submitException">
        <div class="grid gap-4 sm:grid-cols-2">
          <label class="block"
            ><span class="form-label">Occurrence date</span
            ><input
              v-model="exceptionDate"
              type="date"
              class="form-input"
              :aria-invalid="Boolean(exceptionForm.errors.value.occurrence_date)"
              @change="resetDependentExceptionFields"
            /><span v-if="exceptionForm.errors.value.occurrence_date" class="form-error">{{
              exceptionForm.errors.value.occurrence_date
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">Change type</span
            ><select
              v-model="exceptionType"
              class="form-input"
              :aria-invalid="Boolean(exceptionForm.errors.value.exception_type)"
              @change="resetDependentExceptionFields"
            >
              <option value="substitution">Substitution</option>
              <option value="room_change">Room change</option>
              <option value="cancellation">Cancellation</option></select
            ><span v-if="exceptionForm.errors.value.exception_type" class="form-error">{{
              exceptionForm.errors.value.exception_type
            }}</span></label
          >
        </div>
        <label class="block"
          ><span class="form-label">Published meeting</span
          ><select
            v-model="entryUuid"
            class="form-input"
            :aria-invalid="Boolean(exceptionForm.errors.value.entry_uuid)"
          >
            <option value="">Select a meeting</option>
            <option
              v-for="entry in datedEntries.data.value ?? []"
              :key="entry.entry_uuid"
              :value="entry.entry_uuid"
              :disabled="Boolean(entry.open_exception_uuid)"
            >
              {{ formatMinuteOfDay(entry.starts_at_minute) }}–{{
                formatMinuteOfDay(entry.ends_at_minute)
              }}
              · {{ entry.subject_code }} · {{ entry.target_name }} · {{ entry.teacher_name
              }}{{ entry.open_exception_uuid ? ' (already has an exception)' : '' }}
            </option></select
          ><span v-if="exceptionForm.errors.value.entry_uuid" class="form-error">{{
            exceptionForm.errors.value.entry_uuid
          }}</span
          ><span v-else-if="datedEntries.error.value" class="form-error">{{
            datedEntries.error.value.message
          }}</span></label
        >

        <template v-if="exceptionType === 'substitution'">
          <label class="block"
            ><span class="form-label">Approved absence</span
            ><select
              v-model="absenceUuid"
              class="form-input"
              :aria-invalid="Boolean(exceptionForm.errors.value.absence_uuid)"
              disabled
            >
              <option value="">No approved matching absence</option>
              <option
                v-if="selectedEntry?.approved_absence_uuid"
                :value="selectedEntry.approved_absence_uuid"
              >
                {{ selectedEntry.teacher_name }} · {{ exceptionDate }}
              </option></select
            ><span v-if="exceptionForm.errors.value.absence_uuid" class="form-error">{{
              exceptionForm.errors.value.absence_uuid
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">Recommended substitute</span
            ><select
              v-model="substituteTeacherUuid"
              class="form-input"
              :aria-invalid="Boolean(exceptionForm.errors.value.substitute_teacher_uuid)"
            >
              <option value="">Select a qualified available teacher</option>
              <option
                v-for="teacher in recommendations.data.value ?? []"
                :key="teacher.teacher_uuid"
                :value="teacher.teacher_uuid"
              >
                {{ teacher.teacher_name }} · {{ teacher.projected_daily_minutes }}/{{
                  teacher.max_daily_minutes
                }}
                min · score {{ teacher.recommendation_score }}
              </option></select
            ><span v-if="exceptionForm.errors.value.substitute_teacher_uuid" class="form-error">{{
              exceptionForm.errors.value.substitute_teacher_uuid
            }}</span
            ><span v-else-if="recommendations.error.value" class="form-error">{{
              recommendations.error.value.message
            }}</span></label
          >
        </template>

        <label v-if="exceptionType === 'room_change'" class="block"
          ><span class="form-label">Replacement room</span
          ><select
            v-model="replacementRoomUuid"
            class="form-input"
            :aria-invalid="Boolean(exceptionForm.errors.value.replacement_room_uuid)"
          >
            <option value="">Select a room</option>
            <option v-for="room in rooms.data.value ?? []" :key="room.uuid" :value="room.uuid">
              {{ room.code }} · {{ room.name }} ({{ room.capacity }})
            </option></select
          ><span v-if="exceptionForm.errors.value.replacement_room_uuid" class="form-error">{{
            exceptionForm.errors.value.replacement_room_uuid
          }}</span></label
        >

        <label class="block"
          ><span class="form-label">Reason</span
          ><textarea
            v-model="exceptionReason"
            rows="5"
            class="form-input"
            :aria-invalid="Boolean(exceptionForm.errors.value.reason)"
          /><span v-if="exceptionForm.errors.value.reason" class="form-error">{{
            exceptionForm.errors.value.reason
          }}</span></label
        >
        <AppAlert v-if="exceptionError" tone="danger">{{ exceptionError }}</AppAlert>
        <div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="exceptionForm.isSubmitting.value"
            @click="closeException"
            >Cancel</BaseButton
          ><BaseButton type="submit" :disabled="exceptionForm.isSubmitting.value">{{
            exceptionForm.isSubmitting.value ? 'Submitting…' : 'Submit for approval'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>
  </section>
</template>
