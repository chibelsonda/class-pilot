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
import { Archive, Gauge, Pencil, Plus } from 'lucide-vue-next';
import TeacherLoadDrawer from '../components/TeacherLoadDrawer.vue';
import { SUPPORTED_MEETING_DURATIONS } from '@/shared/lib/schedulingDurations';
import { listTeachers } from '@/features/teachers/services/teachersService';
import { listRooms } from '@/features/rooms/services/roomsApi';
import { listSections } from '@/features/sections/services/sectionsApi';
import { listSubjects } from '@/features/subjects/services/subjectsApi';
import {
  isLearningGroup,
  listConfigurations,
} from '@/features/academic-config/services/configurationService';
import type {
  LearningGroupApiRow,
  RoomApiRow,
  SectionApiRow,
  SubjectApiRow,
  TeachingAssignmentApiRow,
} from '@/shared/types/database';
import { assignmentFormSchema, type AssignmentFormValues } from '../schemas/input';
import {
  archiveAssignment,
  listAssignments,
  saveAssignment,
} from '../services/schedulingInputsService';
import { useSchedulingReadiness } from '../composables/useSchedulingReadiness';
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
const loadDrawerOpen = ref(false);
const editingAssignment = ref<TeachingAssignmentApiRow | null>(null);
const assignmentColumns = computed(() => [
  { key: 'subject', label: 'Subject' },
  { key: 'target', label: 'Class target' },
  { key: 'teacher', label: 'Teacher' },
  { key: 'meetings', label: 'Weekly meetings' },
  { key: 'status', label: 'Status' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);
const assignmentsQuery = useQuery({
  queryKey: computed(() => ['teaching-assignments', schoolUuid.value, termUuid.value]),
  queryFn: () => listAssignments(schoolUuid.value ?? '', termUuid.value ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});
const teachersQuery = useQuery({
  queryKey: computed(() => ['scheduling-teacher-options', schoolUuid.value]),
  queryFn: () => listTeachers({ school_uuid: schoolUuid.value ?? '', page: 1, page_size: 100 }),
  enabled: computed(() => Boolean(schoolUuid.value)),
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
const subjectsQuery = useQuery({
  queryKey: computed(() => ['scheduling-subject-options', schoolUuid.value]),
  queryFn: () =>
    listSubjects({
      schoolUuid: schoolUuid.value ?? '',
      schoolYearUuid: schoolYearUuid.value,
      search: '',
      page: 1,
      pageSize: 100,
    }),
  enabled: computed(() => Boolean(schoolUuid.value)),
});
const roomsQuery = useQuery({
  queryKey: computed(() => ['scheduling-room-options', schoolUuid.value]),
  queryFn: () =>
    listRooms({
      schoolUuid: schoolUuid.value ?? '',
      schoolYearUuid: schoolYearUuid.value,
      search: '',
      page: 1,
      pageSize: 100,
    }),
  enabled: computed(() => Boolean(schoolUuid.value)),
});
const groupsQuery = useQuery({
  queryKey: computed(() => [
    'scheduling-learning-group-options',
    schoolUuid.value,
    schoolYearUuid.value,
    termUuid.value,
  ]),
  queryFn: () =>
    listConfigurations('learning-groups', {
      schoolUuid: schoolUuid.value ?? '',
      schoolYearUuid: schoolYearUuid.value,
      academicTermUuid: termUuid.value,
    }),
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});
const readinessQuery = useSchedulingReadiness(schoolUuid, termUuid);
function assignmentDefaults(): AssignmentFormValues {
  return {
    teacher_uuid: '',
    subject_uuid: '',
    target_type: 'section',
    target_uuid: '',
    meetings_per_week: 5,
    meeting_duration_minutes: 45,
    required_instructional_minutes: 225,
    consecutive_periods: 1,
    required_room_type: '',
    preferred_room_uuid: null,
    is_locked: false,
  };
}
const assignmentForm = useForm({
  validationSchema: toTypedSchema(assignmentFormSchema),
  initialValues: assignmentDefaults(),
});
const [assignmentTeacher] = assignmentForm.defineField('teacher_uuid');
const [assignmentSubject] = assignmentForm.defineField('subject_uuid');
const [targetType] = assignmentForm.defineField('target_type');
const [targetUuid] = assignmentForm.defineField('target_uuid');
const [meetingsPerWeek] = assignmentForm.defineField('meetings_per_week');
const [meetingDuration] = assignmentForm.defineField('meeting_duration_minutes');
const [requiredMinutes] = assignmentForm.defineField('required_instructional_minutes');
const [consecutivePeriods] = assignmentForm.defineField('consecutive_periods');
const [assignmentRoomType] = assignmentForm.defineField('required_room_type');
const [preferredRoomUuid] = assignmentForm.defineField('preferred_room_uuid');
const [assignmentLocked] = assignmentForm.defineField('is_locked');

function sectionOptions(): SectionApiRow[] {
  return sectionsQuery.data.value?.items ?? [];
}
function subjectOptions(): SubjectApiRow[] {
  return subjectsQuery.data.value?.items ?? [];
}
function roomOptions(): RoomApiRow[] {
  return roomsQuery.data.value?.items ?? [];
}
function groupOptions(): LearningGroupApiRow[] {
  return (groupsQuery.data.value ?? []).filter(isLearningGroup);
}
function openAssignmentEdit(assignment: TeachingAssignmentApiRow): void {
  editingAssignment.value = assignment;
  submissionError.value = null;
  assignmentForm.resetForm({
    values: {
      teacher_uuid: assignment.teacher_uuid,
      subject_uuid: assignment.subject_uuid,
      target_type: assignment.target_type,
      target_uuid: assignment.target_uuid,
      meetings_per_week: assignment.meetings_per_week,
      meeting_duration_minutes: assignment.meeting_duration_minutes,
      required_instructional_minutes:
        assignment.required_instructional_minutes ??
        assignment.meetings_per_week * assignment.meeting_duration_minutes,
      consecutive_periods: assignment.consecutive_periods,
      required_room_type: assignment.required_room_type ?? '',
      preferred_room_uuid: assignment.preferred_room_uuid,
      is_locked: assignment.is_locked,
    },
  });
  drawerOpen.value = true;
}
const submitAssignment = assignmentForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !termUuid.value) return;
  if (duplicateAssignmentMessage.value) {
    submissionError.value = duplicateAssignmentMessage.value;
    return;
  }
  try {
    submissionError.value = null;
    await saveAssignment(
      schoolUuid.value,
      termUuid.value,
      editingAssignment.value?.uuid ?? null,
      values,
    );
    toast.success('Teaching assignment saved.');
    closeDrawer();
    await refresh('teaching-assignments');
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The teaching assignment could not be saved.';
  }
});
const duplicateAssignment = computed(() => {
  const subjectUuid = assignmentSubject.value;
  const targetUuidValue = targetUuid.value;
  if (!subjectUuid || !targetUuidValue) return null;
  return (
    assignmentsQuery.data.value?.find(
      (assignment) =>
        assignment.uuid !== editingAssignment.value?.uuid &&
        assignment.subject_uuid === subjectUuid &&
        assignment.target_type === targetType.value &&
        assignment.target_uuid === targetUuidValue,
    ) ?? null
  );
});
const duplicateAssignmentMessage = computed(() => {
  const duplicate = duplicateAssignment.value;
  if (!duplicate) return null;
  return `${duplicate.subject_code} is already assigned to ${duplicate.target_name} in this academic term.`;
});
const assignmentReadinessDiagnostics = computed(() => {
  const diagnostics = readinessQuery.data.value ?? [];
  const assignmentUuid = editingAssignment.value?.uuid;
  return diagnostics.filter(
    (diagnostic) =>
      diagnostic.entity_type === 'academic_term' ||
      (assignmentUuid &&
        diagnostic.entity_type === 'teaching_assignment' &&
        diagnostic.entity_uuid === assignmentUuid),
  );
});

watch(targetType, () => {
  if (drawerOpen.value && !editingAssignment.value) targetUuid.value = '';
});

function openCreate(): void {
  submissionError.value = null;
  editingAssignment.value = null;
  assignmentForm.resetForm({ values: assignmentDefaults() });
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  editingAssignment.value = null;
  submissionError.value = null;
}
</script>

<template>
  <SchedulingInputsLayout
    title="Teaching assignments"
    description="Connect teachers, subjects, class groups, and instructional minutes."
    :has-term="Boolean(termUuid)"
    :is-loading="assignmentsQuery.isLoading.value"
    :load-error="assignmentsQuery.error.value?.message"
    :submission-error="submissionError"
  >
    <template #actions>
      <template v-if="canManage">
        <BaseButton variant="secondary" @click="loadDrawerOpen = true"
          ><Gauge :size="16" />Load limits</BaseButton
        >
        <BaseButton @click="openCreate"><Plus :size="17" />Add teaching assignment</BaseButton>
      </template>
    </template>
    <DataTable
      v-if="assignmentsQuery.data.value?.length"
      caption="Teaching assignments"
      :columns="assignmentColumns"
      :total-label="`${assignmentsQuery.data.value.length} teaching assignment${assignmentsQuery.data.value.length === 1 ? '' : 's'}`"
    >
      <tr v-for="assignment in assignmentsQuery.data.value" :key="assignment.uuid">
        <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
          {{ assignment.subject_code }} · {{ assignment.subject_name }}
        </td>
        <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
          {{ assignment.target_name }}
        </td>
        <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
          {{ assignment.teacher_name }}
        </td>
        <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
          {{ assignment.meetings_per_week }} × {{ assignment.meeting_duration_minutes }} min
        </td>
        <td class="px-5 py-4">
          <StatusBadge :tone="assignment.is_locked ? 'warning' : 'neutral'">
            {{ assignment.is_locked ? 'Locked' : 'Flexible' }}
          </StatusBadge>
        </td>
        <td v-if="canManage" class="px-5 py-4 text-right">
          <TableActionMenu :label="`Actions for ${assignment.subject_name} assignment`">
            <TableActionMenuItem
              label="Edit"
              :icon="Pencil"
              @select="openAssignmentEdit(assignment)"
            />
            <TableActionMenuItem
              label="Archive"
              :icon="Archive"
              tone="danger"
              @select="confirmArchive(archiveAssignment, assignment.uuid, 'teaching-assignments')"
            />
          </TableActionMenu>
        </td>
      </tr>
    </DataTable>
    <EmptyState
      v-else
      title="No teaching assignments configured"
      description="Add teacher, subject, class target, and weekly meeting requirements."
    />

    <template #drawers>
      <FormDrawer
        :open="drawerOpen"
        :title="`${editingAssignment ? 'Edit' : 'Add'} teaching assignment`"
        :description="`Configuration applies to ${context.activeSchool?.academic_term_name ?? 'the active term'}.`"
        :close-disabled="assignmentForm.isSubmitting.value"
        @close="closeDrawer"
      >
        <form class="space-y-5" @submit="submitAssignment">
          <label class="block"
            ><span class="form-label">Teacher</span
            ><select
              v-model="assignmentTeacher"
              class="form-input"
              :aria-invalid="Boolean(assignmentForm.errors.value.teacher_uuid)"
            >
              <option value="" disabled>Select a teacher</option>
              <option
                v-for="teacher in teachersQuery.data.value?.teachers ?? []"
                :key="teacher.uuid"
                :value="teacher.uuid"
              >
                {{ teacher.last_name }}, {{ teacher.first_name }}
              </option></select
            ><span v-if="assignmentForm.errors.value.teacher_uuid" class="form-error">{{
              assignmentForm.errors.value.teacher_uuid
            }}</span></label
          ><label class="block"
            ><span class="form-label">Subject</span
            ><select
              v-model="assignmentSubject"
              class="form-input"
              :aria-invalid="Boolean(assignmentForm.errors.value.subject_uuid)"
            >
              <option value="" disabled>Select a subject</option>
              <option v-for="subject in subjectOptions()" :key="subject.uuid" :value="subject.uuid">
                {{ subject.code }} · {{ subject.name }}
              </option></select
            ><span v-if="assignmentForm.errors.value.subject_uuid" class="form-error">{{
              assignmentForm.errors.value.subject_uuid
            }}</span></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Class type</span
              ><select
                v-model="targetType"
                class="form-input"
                :aria-invalid="Boolean(assignmentForm.errors.value.target_type)"
              >
                <option value="section">Section</option>
                <option value="learning_group">Learning group</option>
              </select></label
            ><label
              ><span class="form-label">Class target</span
              ><select
                v-model="targetUuid"
                class="form-input"
                :aria-invalid="Boolean(assignmentForm.errors.value.target_uuid)"
              >
                <option value="" disabled>Select a target</option>
                <option
                  v-for="target in targetType === 'section' ? sectionOptions() : groupOptions()"
                  :key="target.uuid"
                  :value="target.uuid"
                >
                  {{ target.name }}
                </option></select
              ><span v-if="assignmentForm.errors.value.target_uuid" class="form-error">{{
                assignmentForm.errors.value.target_uuid
              }}</span></label
            >
          </div>
          <div
            v-if="duplicateAssignmentMessage"
            class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-800"
            role="alert"
          >
            {{ duplicateAssignmentMessage }}
          </div>
          <section
            v-if="readinessQuery.error.value || assignmentReadinessDiagnostics.length"
            class="rounded-lg border border-slate-200 bg-slate-50 p-4 dark:border-slate-700 dark:bg-slate-950"
            aria-labelledby="assignment-readiness-heading"
          >
            <h2
              id="assignment-readiness-heading"
              class="text-sm font-semibold text-slate-900 dark:text-white"
            >
              Scheduling readiness
            </h2>
            <p class="mt-1 text-xs leading-5 text-slate-600 dark:text-slate-400">
              Checks use the currently saved term inputs. Save this assignment before its
              assignment-specific checks can be evaluated.
            </p>
            <p
              v-if="readinessQuery.error.value"
              class="mt-3 text-sm text-red-700 dark:text-red-400"
              role="alert"
            >
              Saved-term readiness checks are unavailable. You can still review the assignment
              fields, but run readiness checks again before generating a schedule.
            </p>
            <ul
              v-else-if="assignmentReadinessDiagnostics.length"
              class="mt-3 space-y-2"
              aria-label="Relevant scheduling readiness checks"
            >
              <li
                v-for="diagnostic in assignmentReadinessDiagnostics"
                :key="`${diagnostic.code}-${diagnostic.entity_uuid}`"
                class="rounded-md border p-3 text-sm"
                :class="
                  diagnostic.severity === 'error'
                    ? 'border-red-200 bg-red-50 text-red-800 dark:border-red-900 dark:bg-red-950/45 dark:text-red-100'
                    : 'border-amber-200 bg-amber-50 text-amber-900 dark:border-amber-900 dark:bg-amber-950/45 dark:text-amber-100'
                "
              >
                <span class="font-semibold"
                  >{{ diagnostic.severity === 'error' ? 'Blocking' : 'Warning' }}:</span
                >
                {{ diagnostic.message }}
              </li>
            </ul>
          </section>
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Meetings/week</span
              ><input
                v-model="meetingsPerWeek"
                type="number"
                min="1"
                max="12"
                class="form-input"
                :aria-invalid="Boolean(assignmentForm.errors.value.meetings_per_week)" /></label
            ><label
              ><span class="form-label">Minutes/meeting</span
              ><select
                v-model="meetingDuration"
                class="form-input"
                :aria-invalid="Boolean(assignmentForm.errors.value.meeting_duration_minutes)"
              >
                <option
                  v-for="duration in SUPPORTED_MEETING_DURATIONS"
                  :key="duration"
                  :value="duration"
                >
                  {{ duration }} minutes
                </option>
              </select></label
            >
          </div>
          <label class="block"
            ><span class="form-label">Required minutes/week</span
            ><input
              v-model="requiredMinutes"
              type="number"
              min="1"
              max="10000"
              class="form-input"
              :aria-invalid="Boolean(assignmentForm.errors.value.required_instructional_minutes)"
            /><span
              v-if="assignmentForm.errors.value.required_instructional_minutes"
              class="form-error"
              >{{ assignmentForm.errors.value.required_instructional_minutes }}</span
            ></label
          >
          <div class="grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Consecutive periods</span
              ><input
                v-model="consecutivePeriods"
                type="number"
                min="1"
                max="6"
                class="form-input"
                :aria-invalid="Boolean(assignmentForm.errors.value.consecutive_periods)" /></label
            ><label
              ><span class="form-label"
                >Room type <span class="font-normal text-slate-400">(optional)</span></span
              ><input
                v-model="assignmentRoomType"
                class="form-input"
                :aria-invalid="Boolean(assignmentForm.errors.value.required_room_type)"
            /></label>
          </div>
          <label class="block"
            ><span class="form-label"
              >Preferred room <span class="font-normal text-slate-400">(optional)</span></span
            ><select
              v-model="preferredRoomUuid"
              class="form-input"
              :aria-invalid="Boolean(assignmentForm.errors.value.preferred_room_uuid)"
            >
              <option :value="null">No designated room</option>
              <option v-for="room in roomOptions()" :key="room.uuid" :value="room.uuid">
                {{ room.code }} · {{ room.name }}
              </option></select
            ><span v-if="assignmentForm.errors.value.preferred_room_uuid" class="form-error">{{
              assignmentForm.errors.value.preferred_room_uuid
            }}</span></label
          >
          <label class="form-checkbox-row"
            ><input
              v-model="assignmentLocked"
              type="checkbox"
              class="mt-1 size-4 rounded border-slate-300 text-brand-700"
              :aria-invalid="Boolean(assignmentForm.errors.value.is_locked)"
            /><span
              ><span class="block text-sm font-normal text-slate-900">Lock assignment</span
              ><span class="mt-1 block text-sm text-slate-500"
                >Preserve this assignment during partial regeneration.</span
              ></span
            ></label
          >
          <div v-if="submissionError" class="form-error" role="alert">{{ submissionError }}</div>
          <div class="form-drawer-actions pt-3">
            <BaseButton
              variant="secondary"
              :disabled="assignmentForm.isSubmitting.value"
              @click="closeDrawer"
              >Cancel</BaseButton
            ><BaseButton type="submit" :disabled="assignmentForm.isSubmitting.value">{{
              assignmentForm.isSubmitting.value
                ? editingAssignment
                  ? 'Updating…'
                  : 'Saving…'
                : editingAssignment
                  ? 'Update'
                  : 'Save'
            }}</BaseButton>
          </div>
        </form>
      </FormDrawer>
      <TeacherLoadDrawer v-model:open="loadDrawerOpen" />
    </template>
  </SchedulingInputsLayout>
</template>
