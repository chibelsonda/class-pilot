<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { uuidSchema } from '@/shared/schemas/identifiers';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  BarChart3,
  CalendarRange,
  CircleAlert,
  Download,
  FileSpreadsheet,
  Printer,
  Redo2,
  Send,
  ShieldCheck,
  Undo2,
  Upload,
} from 'lucide-vue-next';
import { useSchedulerStore } from '@/features/scheduler/stores/scheduler';
import { listAllSubjects } from '@/features/subjects/services/subjectsApi';
import { useTeacherPhotoUrls } from '@/features/teachers/composables/useTeacherPhotoUrls';
import {
  getScheduleEntries,
  listScheduleVersions,
} from '@/features/scheduler/services/scheduleService';
import { useContextStore } from '@/features/settings/stores/context';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import { useToast } from '@/shared/composables/useToast';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { isBackendResourcesEnabled, isBackendSchedulesEnabled } from '@/shared/lib/env';
import { scheduleConflictMetadata } from '@/shared/lib/scheduleOperationError';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { formatMinuteOfDay } from '@/shared/utils/time';
import ScheduleDensityToggle from '../components/ScheduleDensityToggle.vue';
import ScheduleInputNotice from '../components/ScheduleInputNotice.vue';
import TimetableTimelineGrid from '../components/TimetableTimelineGrid.vue';
import { useScheduleDensity } from '../composables/useScheduleDensity';
import { reportOptionsSchema, type ReportOptionsValues } from '../schemas/reporting';
import type { ScheduleEntryDisplay as DisplayEntry } from '../lib/scheduleEntry';
import {
  blockingConflictReasonLabel,
  findBlockingEntryReasons,
  type BlockingConflictReason,
} from '../lib/scheduleConflictHighlight';
import {
  reviewDecisionSchema,
  scheduleEntryEditSchema,
  scheduleEntrySwapSchema,
  type ReviewDecisionValues,
  type ScheduleEntryEditValues,
  type ScheduleEntrySwapValues,
} from '../schemas/workflow';
import {
  getScheduleEditHistory,
  getScheduleEntryEditOptions,
  listScheduleReviews,
  restoreScheduleEdit,
  submitReviewDecision,
  swapScheduleEntries,
  transitionScheduleVersion,
  updateScheduleEntry,
} from '../services/workflowService';
import { validateScheduleDraft } from '../services/workflowApi';
import {
  buildScheduleCsv,
  buildScheduleExcelXml,
  compareScheduleEntries,
  downloadReportFile,
  downloadSchedulePdf,
  printSchedule,
  type TimetableReportEntry,
} from '../services/reporting';
import { listConfiguredTermTimeSlots } from '../services/timetableTimeSlots';

const context = useContextStore();
const scheduler = useSchedulerStore();
const queryClient = useQueryClient();
const toast = useToast();
const route = useRoute();
const router = useRouter();
const selectedVersionUuid = ref('');
const versionHeading = ref<HTMLElement | null>(null);
const selectedSubjectUuid = ref('');
const editingEntry = ref<DisplayEntry | null>(null);
const swappingEntry = ref<DisplayEntry | null>(null);
const editDrawerOpen = ref(false);
const swapDrawerOpen = ref(false);
const reviewDrawerOpen = ref(false);
const reportDrawerOpen = ref(false);
const reviewAction = ref<ReviewDecisionValues['action']>('approve');
const workflowError = ref<string | null>(null);
const blockingEntryUuids = ref<string[]>([]);
const blockingEntryReasons = ref<Record<string, BlockingConflictReason[]>>({});
const reportError = ref<string | null>(null);
const reportGenerating = ref(false);
const schoolUuid = computed(() => context.activeSchoolUuid);
const termUuid = computed(() => context.activeTermUuid);
const { teacherPhotoUrlFor } = useTeacherPhotoUrls(schoolUuid);
const { density: scheduleDensity } = useScheduleDensity();
const hasHostedContext = computed(() =>
  Boolean(isBackendSchedulesEnabled && schoolUuid.value && termUuid.value),
);
const catalogDataConfigured = isBackendResourcesEnabled;
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const isAdministrator = computed(() => roles.value.includes('school_administrator'));
const canManageDraft = computed(
  () =>
    (selectedVersion.value?.status === 'draft' ||
      selectedVersion.value?.status === 'changes_requested') &&
    (isAdministrator.value || roles.value.includes('school_scheduler')),
);
const canEdit = computed(() => canManageDraft.value && !selectedVersion.value?.inputs_stale);
const canApprove = computed(() => isAdministrator.value || roles.value.includes('principal'));
const days = [
  { value: 1, label: 'Monday' },
  { value: 2, label: 'Tuesday' },
  { value: 3, label: 'Wednesday' },
  { value: 4, label: 'Thursday' },
  { value: 5, label: 'Friday' },
  { value: 6, label: 'Saturday' },
] as const;

const {
  defineField: defineReportField,
  errors: reportErrors,
  resetForm: resetReportForm,
} = useForm<ReportOptionsValues>({
  validationSchema: toTypedSchema(reportOptionsSchema),
  initialValues: { comparison_version_uuid: '' },
});
const [comparisonVersionUuid] = defineReportField('comparison_version_uuid');

const versionsQuery = useQuery({
  queryKey: computed(() => ['schedule-versions', schoolUuid.value, termUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !termUuid.value) throw new Error('Select an active school term.');
    return listScheduleVersions(schoolUuid.value, termUuid.value);
  },
  enabled: hasHostedContext,
});

watch(
  [() => versionsQuery.data.value, () => route.query.version],
  ([versions, requested]) => {
    if (!versions?.length) {
      selectedVersionUuid.value = '';
      return;
    }
    const version = uuidSchema.safeParse(requested);
    if (version.success && versions.some((item) => item.version_uuid === version.data)) {
      selectedVersionUuid.value = version.data;
      return;
    }
    if (!versions.some((version) => version.version_uuid === selectedVersionUuid.value)) {
      selectedVersionUuid.value = versions[0]?.version_uuid ?? '';
    }
  },
  { immediate: true },
);

async function rememberSelectedVersion(): Promise<void> {
  await router.replace({
    query: { ...route.query, version: selectedVersionUuid.value || undefined },
  });
}

const entriesQuery = useQuery({
  queryKey: computed(() => ['schedule-entries', schoolUuid.value, selectedVersionUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !selectedVersionUuid.value)
      throw new Error('Select a schedule version.');
    return getScheduleEntries(schoolUuid.value, selectedVersionUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && selectedVersionUuid.value)),
});

const subjectsQuery = useQuery({
  queryKey: computed(() => ['subject-records', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select an active school.');
    return listAllSubjects(schoolUuid.value);
  },
  enabled: computed(() => Boolean(catalogDataConfigured && schoolUuid.value)),
});

const configuredTimeSlotsQuery = useQuery({
  queryKey: computed(() => ['timetable-time-slots', schoolUuid.value, termUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !termUuid.value) throw new Error('Select an active school term.');
    return listConfiguredTermTimeSlots(schoolUuid.value, termUuid.value);
  },
  enabled: hasHostedContext,
});

const comparisonEntriesQuery = useQuery({
  queryKey: computed(() => ['schedule-entries', schoolUuid.value, comparisonVersionUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !comparisonVersionUuid.value)
      throw new Error('Select a comparison version.');
    return getScheduleEntries(schoolUuid.value, comparisonVersionUuid.value);
  },
  enabled: computed(() =>
    Boolean(reportDrawerOpen.value && schoolUuid.value && comparisonVersionUuid.value),
  ),
});

const reviewsQuery = useQuery({
  queryKey: computed(() => ['schedule-reviews', schoolUuid.value, selectedVersionUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !selectedVersionUuid.value)
      throw new Error('Select a schedule version.');
    return listScheduleReviews(schoolUuid.value, selectedVersionUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && selectedVersionUuid.value)),
});

const editOptionsQuery = useQuery({
  queryKey: computed(() => [
    'schedule-entry-edit-options',
    schoolUuid.value,
    selectedVersionUuid.value,
    editingEntry.value?.entry_uuid,
  ]),
  queryFn: () => {
    if (!schoolUuid.value || !selectedVersionUuid.value || !editingEntry.value) {
      throw new Error('Select a schedule entry.');
    }
    return getScheduleEntryEditOptions(
      schoolUuid.value,
      selectedVersionUuid.value,
      editingEntry.value.entry_uuid,
    );
  },
  enabled: computed(() => Boolean(editDrawerOpen.value && canEdit.value && editingEntry.value)),
});

const selectedVersion = computed(() =>
  versionsQuery.data.value?.find((version) => version.version_uuid === selectedVersionUuid.value),
);
const editHistoryQuery = useQuery({
  queryKey: computed(() => ['schedule-edit-history', schoolUuid.value, selectedVersionUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !selectedVersionUuid.value)
      throw new Error('Select a schedule version.');
    return getScheduleEditHistory(schoolUuid.value, selectedVersionUuid.value);
  },
  enabled: computed(() => Boolean(canEdit.value && schoolUuid.value && selectedVersionUuid.value)),
});
const assignmentMap = computed(
  () => new Map(scheduler.fixtureProblem?.assignments.map((item) => [item.uuid, item])),
);
const teacherMap = computed(
  () => new Map(scheduler.fixtureProblem?.teachers.map((item) => [item.uuid, item])),
);
const roomMap = computed(
  () => new Map(scheduler.fixtureProblem?.rooms.map((item) => [item.uuid, item])),
);
const fixtureEntries = computed<DisplayEntry[]>(() =>
  (scheduler.latestResult?.entries ?? []).map((entry) => {
    const assignment = assignmentMap.value.get(entry.assignment_uuid);
    return {
      entry_uuid: `${entry.assignment_uuid}-${entry.meeting_index}`,
      assignment_uuid: entry.assignment_uuid,
      meeting_index: entry.meeting_index,
      teacher_uuid: entry.teacher_uuid,
      subject_uuid: assignment?.subject_uuid ?? entry.subject_uuid,
      subject_code: assignment?.subject_code ?? 'SUBJECT',
      subject_name: assignment?.subject_name ?? 'Subject',
      target_uuid: entry.section_uuid,
      target_name: assignment?.section_name ?? 'Section',
      teacher_name: teacherMap.value.get(entry.teacher_uuid)?.display_name ?? 'Teacher',
      room_name: roomMap.value.get(entry.room_uuid)?.name ?? 'Room',
      room_uuid: entry.room_uuid,
      time_slot_uuid: entry.time_slot_uuid,
      day_of_week: entry.day,
      starts_at_minute: entry.start_minute,
      ends_at_minute: entry.end_minute,
      is_locked: entry.is_locked,
    };
  }),
);
const entries = computed<DisplayEntry[]>(() => {
  if (selectedVersionUuid.value) return entriesQuery.data.value ?? [];
  return fixtureEntries.value;
});
const subjectFilterOptions = computed(() => {
  const subjectRecords = new Map(
    subjectsQuery.data.value?.map((subject) => [subject.uuid, subject]) ?? [],
  );
  const subjects = new Map<string, { uuid: string; name: string; code: string | null }>();
  for (const entry of entries.value) {
    const subject = subjectRecords.get(entry.subject_uuid);
    subjects.set(entry.subject_uuid, {
      uuid: entry.subject_uuid,
      name: entry.subject_name,
      code: subject?.code ?? null,
    });
  }
  return [...subjects.values()].sort((left, right) =>
    left.name.localeCompare(right.name, undefined, { numeric: true, sensitivity: 'base' }),
  );
});
const visibleEntries = computed(() =>
  selectedSubjectUuid.value
    ? entries.value.filter((entry) => entry.subject_uuid === selectedSubjectUuid.value)
    : entries.value,
);
watch(subjectFilterOptions, (options) => {
  if (
    selectedSubjectUuid.value &&
    !options.some((subject) => subject.uuid === selectedSubjectUuid.value)
  ) {
    selectedSubjectUuid.value = '';
  }
});
const comparisonVersion = computed(() =>
  versionsQuery.data.value?.find((version) => version.version_uuid === comparisonVersionUuid.value),
);
const comparison = computed(() => {
  if (!comparisonVersionUuid.value || !comparisonEntriesQuery.data.value) return null;
  return compareScheduleEntries(comparisonEntriesQuery.data.value, entries.value);
});
const swapCandidates = computed(() =>
  entries.value
    .filter((entry) => entry.entry_uuid !== swappingEntry.value?.entry_uuid && !entry.is_locked)
    .sort(
      (left, right) =>
        left.day_of_week - right.day_of_week ||
        left.starts_at_minute - right.starts_at_minute ||
        left.target_name.localeCompare(right.target_name),
    ),
);
const displaySource = computed(() =>
  selectedVersionUuid.value
    ? `Version ${selectedVersion.value?.version_number ?? ''}`
    : fixtureEntries.value.length
      ? 'Unsaved fixture'
      : '',
);
const subjectColorByUuid = computed(
  () => new Map(subjectsQuery.data.value?.map((subject) => [subject.uuid, subject.color]) ?? []),
);

const blockingEntries = computed(() =>
  blockingEntryUuids.value
    .map((entryUuid) => entries.value.find((entry) => entry.entry_uuid === entryUuid))
    .filter((entry): entry is DisplayEntry => Boolean(entry)),
);
const blockingEntrySummary = computed(() => {
  const [entry] = blockingEntries.value;
  if (!entry) return '';
  const additionalCount = blockingEntries.value.length - 1;
  const reason = blockingReasonFor(entry.entry_uuid);
  const summary = `${reason ? `${reason} — ` : ''}${entry.subject_name} · ${entry.target_name} · ${dayLabel(entry.day_of_week)} ${formatMinuteOfDay(entry.starts_at_minute)}–${formatMinuteOfDay(entry.ends_at_minute)}`;
  return additionalCount > 0 ? `${summary} and ${additionalCount} more` : summary;
});

function dayLabel(day: number): string {
  return days.find((item) => item.value === day)?.label ?? `Day ${day}`;
}

function clearConflictHighlight(): void {
  blockingEntryUuids.value = [];
  blockingEntryReasons.value = {};
}

function blockingReasonFor(entryUuid: string): string | null {
  const reasons = blockingEntryReasons.value[entryUuid];
  return reasons ? blockingConflictReasonLabel(reasons) : null;
}

const reportContext = computed(() => ({
  schoolName: context.activeSchool?.name ?? 'School timetable',
  termName: context.activeSchool?.academic_term_name ?? 'Academic term',
  versionLabel: selectedVersion.value
    ? `Version ${selectedVersion.value.version_number}`
    : 'Unsaved fixture',
}));

function reportFileName(extension: string): string {
  const school = reportContext.value.schoolName
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
  const version = selectedVersion.value?.version_number ?? 'fixture';
  return `${school || 'school'}-timetable-v${version}.${extension}`;
}

function openReports(): void {
  resetReportForm({ values: { comparison_version_uuid: '' } });
  reportError.value = null;
  reportDrawerOpen.value = true;
}

function downloadCsvReport(): void {
  downloadReportFile(
    reportFileName('csv'),
    buildScheduleCsv(entries.value),
    'text/csv;charset=utf-8',
  );
}

function downloadExcelReport(): void {
  downloadReportFile(
    reportFileName('xls'),
    buildScheduleExcelXml(entries.value, reportContext.value),
    'application/vnd.ms-excel;charset=utf-8',
  );
}

async function downloadPdfReport(): Promise<void> {
  reportGenerating.value = true;
  reportError.value = null;
  try {
    await downloadSchedulePdf(reportFileName('pdf'), entries.value, reportContext.value);
  } catch (error) {
    reportError.value = error instanceof Error ? error.message : 'The PDF could not be created.';
  } finally {
    reportGenerating.value = false;
  }
}

function printTimetable(): void {
  reportError.value = null;
  try {
    printSchedule(entries.value, reportContext.value);
  } catch (error) {
    reportError.value =
      error instanceof Error ? error.message : 'The printable timetable could not be opened.';
  }
}

function placementLabel(entry: TimetableReportEntry | null): string {
  if (!entry) return 'Not present';
  return `${dayLabel(entry.day_of_week)} · ${formatMinuteOfDay(entry.starts_at_minute)}–${formatMinuteOfDay(entry.ends_at_minute)} · ${entry.room_name}`;
}

const {
  defineField: defineEditField,
  errors: editErrors,
  handleSubmit: handleEditSubmit,
  isSubmitting: editSubmitting,
  resetForm: resetEditForm,
} = useForm<ScheduleEntryEditValues>({
  validationSchema: toTypedSchema(scheduleEntryEditSchema),
  initialValues: { time_slot_uuid: '', room_uuid: '' },
});
const [editTimeSlotUuid] = defineEditField('time_slot_uuid');
const [editRoomUuid] = defineEditField('room_uuid');

const {
  defineField: defineSwapField,
  errors: swapErrors,
  handleSubmit: handleSwapSubmit,
  isSubmitting: swapSubmitting,
  resetForm: resetSwapForm,
} = useForm<ScheduleEntrySwapValues>({
  validationSchema: toTypedSchema(scheduleEntrySwapSchema),
  initialValues: { second_entry_uuid: '' },
});
const [secondEntryUuid] = defineSwapField('second_entry_uuid');

const {
  defineField: defineReviewField,
  errors: reviewErrors,
  handleSubmit: handleReviewSubmit,
  isSubmitting: reviewSubmitting,
  resetForm: resetReviewForm,
} = useForm<ReviewDecisionValues>({
  validationSchema: toTypedSchema(reviewDecisionSchema),
  initialValues: { action: 'approve', comment: '' },
});
const [reviewComment] = defineReviewField('comment');

function openEntryEditor(entry: DisplayEntry): void {
  if (!canEdit.value || !selectedVersionUuid.value) return;
  workflowError.value = null;
  clearConflictHighlight();
  editingEntry.value = entry;
  resetEditForm({
    values: { time_slot_uuid: entry.time_slot_uuid, room_uuid: entry.room_uuid },
  });
  editDrawerOpen.value = true;
}

function closeEntryEditor(): void {
  if (editSubmitting.value) return;
  editDrawerOpen.value = false;
  editingEntry.value = null;
}

function openSwapEditor(entry: DisplayEntry): void {
  if (!canEdit.value || entry.is_locked || !selectedVersionUuid.value) return;
  workflowError.value = null;
  clearConflictHighlight();
  swappingEntry.value = entry;
  resetSwapForm({ values: { second_entry_uuid: '' } });
  swapDrawerOpen.value = true;
}

function closeSwapEditor(): void {
  if (swapSubmitting.value) return;
  swapDrawerOpen.value = false;
  swappingEntry.value = null;
}

const saveEntry = handleEditSubmit(async (values) => {
  if (!schoolUuid.value || !selectedVersion.value || !editingEntry.value) return;
  workflowError.value = null;
  clearConflictHighlight();
  try {
    await updateScheduleEntry(
      schoolUuid.value,
      selectedVersion.value.version_uuid,
      selectedVersion.value.revision,
      editingEntry.value.entry_uuid,
      values,
    );
    toast.success(`${editingEntry.value.subject_name} was rescheduled.`);
    editDrawerOpen.value = false;
    editingEntry.value = null;
    await refreshScheduleData();
  } catch (error) {
    workflowError.value =
      error instanceof Error ? error.message : 'The timetable entry could not be updated.';
    clearConflictHighlight();
    const conflict = scheduleConflictMetadata(error);
    const selectedSlot = editOptionsQuery.data.value?.time_slots.find(
      (slot) => slot.uuid === values.time_slot_uuid,
    );
    if (selectedSlot && editingEntry.value) {
      const blockerReasons = findBlockingEntryReasons({
        entries: entries.value,
        movingEntry: editingEntry.value,
        selectedSlot,
        selectedRoomUuid: values.room_uuid,
        conflict,
      });
      blockingEntryReasons.value = blockerReasons;
      blockingEntryUuids.value = Object.keys(blockerReasons);
      if (!conflict && blockingEntryUuids.value.length > 0) {
        workflowError.value =
          'Schedule conflict: The highlighted meeting already uses the selected teacher, section, learning group, or room during this time.';
      }
    }
  }
});

const saveSwap = handleSwapSubmit(async (values) => {
  if (!schoolUuid.value || !selectedVersion.value || !swappingEntry.value) return;
  workflowError.value = null;
  try {
    await swapScheduleEntries(
      schoolUuid.value,
      selectedVersion.value.version_uuid,
      selectedVersion.value.revision,
      swappingEntry.value.entry_uuid,
      values,
    );
    toast.success(
      `${swappingEntry.value.subject_name} exchanged time placements with the selected meeting.`,
    );
    swapDrawerOpen.value = false;
    swappingEntry.value = null;
    await refreshScheduleData();
  } catch (error) {
    workflowError.value =
      error instanceof Error ? error.message : 'The timetable entries could not be swapped.';
  }
});

function openReview(action: ReviewDecisionValues['action']): void {
  reviewAction.value = action;
  workflowError.value = null;
  resetReviewForm({ values: { action, comment: '' } });
  reviewDrawerOpen.value = true;
}

const saveReviewDecision = handleReviewSubmit(async (values) => {
  if (!schoolUuid.value || !selectedVersion.value) return;
  workflowError.value = null;
  try {
    const result = await submitReviewDecision(
      schoolUuid.value,
      selectedVersion.value.version_uuid,
      selectedVersion.value.revision,
      values,
    );
    toast.success(result.status === 'approved' ? 'Schedule approved.' : 'Changes requested.');
    reviewDrawerOpen.value = false;
    await refreshWorkflow();
  } catch (error) {
    workflowError.value =
      error instanceof Error ? error.message : 'The review decision could not be saved.';
  }
});

const transitionMutation = useMutation({
  mutationFn: async (action: 'submit_review' | 'publish') => {
    if (!schoolUuid.value || !selectedVersion.value) throw new Error('Select a schedule version.');
    return transitionScheduleVersion(
      schoolUuid.value,
      selectedVersion.value.version_uuid,
      selectedVersion.value.revision,
      action,
    );
  },
  onSuccess: async (result) => {
    toast.success(
      result.status === 'published'
        ? 'Schedule published and locked.'
        : 'Schedule submitted for review.',
    );
    workflowError.value = null;
    await refreshWorkflow();
  },
  onError: (error) => {
    workflowError.value = error.message;
  },
});

const validateDraftMutation = useMutation({
  mutationFn: (input: Parameters<typeof validateScheduleDraft>[0] & { termUuid: string }) =>
    validateScheduleDraft(input),
  onSuccess: async (result, input) => {
    toast.success('Draft validated. The saved meetings are ready for editing and review.');
    await Promise.all([
      queryClient.invalidateQueries({
        queryKey: ['schedule-versions', input.schoolUuid, input.termUuid],
      }),
      queryClient.invalidateQueries({
        queryKey: ['schedule-view-versions', input.schoolUuid, input.termUuid],
      }),
    ]);
    if (
      schoolUuid.value === input.schoolUuid &&
      selectedVersionUuid.value === result.version_uuid
    ) {
      await nextTick();
      versionHeading.value?.focus();
    }
  },
  onError: (error, input) => {
    if (
      schoolUuid.value === input.schoolUuid &&
      selectedVersionUuid.value === input.scheduleVersionUuid
    ) {
      workflowError.value = error.message;
    }
    return queryClient.invalidateQueries({
      queryKey: ['schedule-versions', input.schoolUuid, input.termUuid],
    });
  },
});

function validateDraft(): void {
  const version = selectedVersion.value;
  if (
    !schoolUuid.value ||
    !termUuid.value ||
    !canManageDraft.value ||
    !version?.inputs_unverified ||
    validateDraftMutation.isPending.value
  )
    return;

  workflowError.value = null;
  validateDraftMutation.mutate({
    schoolUuid: schoolUuid.value,
    termUuid: termUuid.value,
    scheduleVersionUuid: version.version_uuid,
    expectedRevision: version.revision,
  });
}

const restoreMutation = useMutation({
  mutationFn: async (direction: 'undo' | 'redo') => {
    if (!schoolUuid.value || !selectedVersion.value) throw new Error('Select a schedule version.');
    return restoreScheduleEdit(
      schoolUuid.value,
      selectedVersion.value.version_uuid,
      selectedVersion.value.revision,
      direction,
    );
  },
  onSuccess: async (_result, direction) => {
    toast.success(direction === 'undo' ? 'Last timetable edit undone.' : 'Edit restored.');
    workflowError.value = null;
    await refreshScheduleData();
  },
  onError: (error) => {
    workflowError.value = error.message;
  },
});

async function refreshScheduleData(): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: ['schedule-versions', schoolUuid.value] }),
    queryClient.invalidateQueries({ queryKey: ['schedule-entries', schoolUuid.value] }),
    queryClient.invalidateQueries({ queryKey: ['schedule-reviews', schoolUuid.value] }),
    queryClient.invalidateQueries({ queryKey: ['schedule-edit-history', schoolUuid.value] }),
  ]);
}

async function refreshWorkflow(): Promise<void> {
  await refreshScheduleData();
}

const { requestConfirmation } = useConfirmationDialog();

async function publishSchedule(): Promise<void> {
  const confirmed = await requestConfirmation({
    title: 'Publish approved schedule?',
    message: 'Published entries become immutable and cannot be edited.',
    confirmLabel: 'Publish',
  });
  if (confirmed) transitionMutation.mutate('publish');
}
</script>

<template>
  <section aria-labelledby="timetable-title">
    <div class="flex flex-col justify-between gap-5 lg:flex-row lg:items-end">
      <div>
        <div class="mb-2 flex items-center gap-2">
          <p class="text-sm font-normal text-brand-700 dark:text-brand-400">Weekly view</p>
          <StatusBadge
            v-if="selectedVersion"
            :tone="selectedVersion.status === 'published' ? 'success' : 'neutral'"
          >
            {{ selectedVersion.status }}
          </StatusBadge>
          <StatusBadge v-else-if="fixtureEntries.length" tone="warning"
            >Unsaved fixture</StatusBadge
          >
        </div>
        <h1
          id="timetable-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Master timetable
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Browse versioned school schedules. Adjacent half-open time intervals are valid and do not
          conflict.
        </p>
      </div>
      <div class="flex w-full flex-col gap-3 sm:flex-row lg:w-auto">
        <div v-if="versionsQuery.data.value?.length" class="w-full sm:w-72">
          <label
            for="schedule-version"
            class="text-xs font-normal uppercase tracking-wide text-slate-500"
            >Schedule version</label
          >
          <select
            id="schedule-version"
            v-model="selectedVersionUuid"
            class="mt-2 w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-sm font-semibold text-slate-900 outline-none focus:border-brand-600 dark:border-slate-700 dark:bg-slate-900 dark:text-white"
            @change="rememberSelectedVersion"
          >
            <option
              v-for="version in versionsQuery.data.value"
              :key="version.version_uuid"
              :value="version.version_uuid"
            >
              Version {{ version.version_number }} · {{ version.status }} ·
              {{ version.entry_count }} meetings
            </option>
          </select>
        </div>
        <div v-if="subjectFilterOptions.length" class="w-full sm:w-72">
          <label
            for="timetable-subject-filter"
            class="text-xs font-normal uppercase tracking-wide text-slate-500"
            >Subject</label
          >
          <select
            id="timetable-subject-filter"
            v-model="selectedSubjectUuid"
            class="mt-2 w-full rounded-lg border border-slate-300 bg-white px-3 py-2.5 text-sm font-semibold text-slate-900 outline-none focus:border-brand-600 dark:border-slate-700 dark:bg-slate-900 dark:text-white"
          >
            <option value="">All subjects</option>
            <option
              v-for="subject in subjectFilterOptions"
              :key="subject.uuid"
              :value="subject.uuid"
            >
              {{ subject.code ? `${subject.code} · ${subject.name}` : subject.name }}
            </option>
          </select>
          <p v-if="selectedSubjectUuid" class="mt-1 text-xs text-slate-500">
            Showing {{ visibleEntries.length }} of {{ entries.length }} meetings
          </p>
        </div>
        <div class="flex items-end">
          <ScheduleDensityToggle v-model="scheduleDensity" />
        </div>
      </div>
    </div>

    <div
      v-if="
        versionsQuery.error.value ||
        entriesQuery.error.value ||
        configuredTimeSlotsQuery.error.value
      "
      class="mt-6 flex gap-3 rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-800"
      role="alert"
    >
      <CircleAlert :size="18" class="shrink-0" />
      {{
        versionsQuery.error.value?.message ??
        entriesQuery.error.value?.message ??
        configuredTimeSlotsQuery.error.value?.message
      }}
    </div>

    <div
      v-if="workflowError"
      class="mt-6 flex gap-3 rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-800"
      role="alert"
    >
      <CircleAlert :size="18" class="shrink-0" />
      <div>
        <p>{{ workflowError }}</p>
        <p v-if="blockingEntrySummary" class="mt-1 font-bold">
          Blocking meeting: {{ blockingEntrySummary }}
        </p>
      </div>
    </div>

    <div
      v-if="selectedVersion"
      class="mt-6 grid gap-4 lg:grid-cols-[1fr_auto] lg:items-center rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
    >
      <div>
        <div class="flex flex-wrap items-center gap-2">
          <h2
            ref="versionHeading"
            tabindex="-1"
            class="text-base font-bold text-slate-950 dark:text-white"
          >
            Version {{ selectedVersion.version_number }}
          </h2>
          <StatusBadge
            :tone="
              selectedVersion.status === 'published'
                ? 'success'
                : selectedVersion.status === 'changes_requested'
                  ? 'warning'
                  : 'neutral'
            "
          >
            {{ selectedVersion.status.replaceAll('_', ' ') }}
          </StatusBadge>
          <span class="text-xs font-normal text-slate-500"
            >Revision {{ selectedVersion.revision }}</span
          >
        </div>
        <p class="mt-2 text-sm text-slate-600 dark:text-slate-400">
          {{ selectedVersion.entry_count }} meetings · Seed
          {{ selectedVersion.seed ?? 'not recorded' }}
          <span v-if="selectedVersion.status === 'published'">
            · Published schedules are immutable.</span
          >
        </p>
        <ScheduleInputNotice
          :version="selectedVersion"
          :versions="versionsQuery.data.value ?? []"
          :can-validate="canManageDraft"
          :validating="validateDraftMutation.isPending.value"
          @validate="validateDraft"
        />
      </div>
      <div class="flex flex-wrap gap-2">
        <BaseButton variant="secondary" @click="openReports">
          <BarChart3 :size="16" />Reports and comparison
        </BaseButton>
        <BaseButton
          v-if="canEdit"
          variant="secondary"
          :disabled="restoreMutation.isPending.value || !editHistoryQuery.data.value?.can_undo"
          @click="restoreMutation.mutate('undo')"
        >
          <Undo2 :size="16" />Undo
        </BaseButton>
        <BaseButton
          v-if="canEdit"
          variant="secondary"
          :disabled="restoreMutation.isPending.value || !editHistoryQuery.data.value?.can_redo"
          @click="restoreMutation.mutate('redo')"
        >
          <Redo2 :size="16" />Redo
        </BaseButton>
        <BaseButton
          v-if="canEdit"
          variant="secondary"
          :disabled="transitionMutation.isPending.value"
          @click="transitionMutation.mutate('submit_review')"
        >
          <Send :size="16" />Submit for review
        </BaseButton>
        <template v-if="selectedVersion.status === 'under_review' && canApprove">
          <BaseButton variant="secondary" @click="openReview('request_changes')"
            >Request changes</BaseButton
          >
          <BaseButton
            :disabled="Boolean(selectedVersion.inputs_stale)"
            @click="openReview('approve')"
            ><ShieldCheck :size="16" />Approve</BaseButton
          >
        </template>
        <BaseButton
          v-if="selectedVersion.status === 'approved' && canApprove"
          :disabled="selectedVersion.inputs_stale || transitionMutation.isPending.value"
          @click="publishSchedule"
        >
          <Upload :size="16" />Publish schedule
        </BaseButton>
      </div>
    </div>

    <div
      v-if="entriesQuery.isLoading.value"
      class="mt-8 rounded-xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
      role="status"
    >
      Loading {{ displaySource }}…
    </div>

    <div v-else-if="visibleEntries.length" class="mt-8">
      <TimetableTimelineGrid
        :entries="visibleEntries"
        :days="days"
        :configured-slots="configuredTimeSlotsQuery.data.value ?? []"
        :subject-color-by-uuid="subjectColorByUuid"
        :teacher-photo-url-for="teacherPhotoUrlFor"
        :can-edit="canEdit"
        :compact="scheduleDensity === 'compact'"
        :blocking-entry-uuids="blockingEntryUuids"
        grid-label="Weekly master timetable. Scroll to view additional times and days."
        @move="openEntryEditor"
        @swap="openSwapEditor"
      />
    </div>

    <div v-else-if="!versionsQuery.isLoading.value" class="mt-8">
      <EmptyState
        :title="selectedSubjectUuid ? 'No meetings for this subject' : 'No schedule version yet'"
        :description="
          selectedSubjectUuid
            ? 'Choose another subject or select All subjects to view the complete timetable.'
            : 'Resolve readiness checks and generate a validated draft. Test-fixture results can also be previewed here but are never represented as school schedules.'
        "
      >
        <RouterLink
          :to="{ name: 'scheduler' }"
          class="inline-flex items-center gap-2 rounded-lg bg-brand-700 px-4 py-2.5 text-sm font-bold text-white hover:bg-brand-800"
        >
          <CalendarRange :size="17" />Open generator
        </RouterLink>
      </EmptyState>
    </div>

    <div
      v-if="canEdit && editHistoryQuery.data.value?.operations.length"
      class="mt-6 rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
    >
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 class="text-base font-bold text-slate-950 dark:text-white">Edit history</h2>
          <p class="mt-1 text-sm text-slate-500">The latest 25 move and swap operations.</p>
        </div>
        <span class="text-xs font-normal text-slate-500">Undo and redo are version-wide</span>
      </div>
      <div class="mt-4 divide-y divide-slate-100 dark:divide-slate-800">
        <div
          v-for="operation in editHistoryQuery.data.value.operations"
          :key="operation.operation_uuid"
          class="flex flex-wrap items-center justify-between gap-3 py-3 first:pt-0 last:pb-0"
        >
          <div>
            <p class="text-sm font-bold capitalize text-slate-900 dark:text-white">
              {{ operation.operation_type }} · {{ operation.entry_count }}
              {{ operation.entry_count === 1 ? 'meeting' : 'meetings' }}
            </p>
            <p class="mt-1 text-xs text-slate-500">{{ operation.actor_display_name }}</p>
          </div>
          <div class="text-right">
            <StatusBadge
              :tone="
                operation.is_superseded ? 'neutral' : operation.is_applied ? 'success' : 'warning'
              "
            >
              {{
                operation.is_superseded ? 'superseded' : operation.is_applied ? 'applied' : 'undone'
              }}
            </StatusBadge>
            <p class="mt-1 text-xs text-slate-500">
              {{ new Date(operation.created_at).toLocaleString() }}
            </p>
          </div>
        </div>
      </div>
    </div>

    <div
      v-if="selectedVersion && reviewsQuery.data.value?.length"
      class="mt-6 rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
    >
      <h2 class="text-base font-bold text-slate-950 dark:text-white">Review history</h2>
      <div class="mt-4 divide-y divide-slate-100 dark:divide-slate-800">
        <div
          v-for="review in reviewsQuery.data.value"
          :key="review.review_uuid"
          class="py-3 first:pt-0 last:pb-0"
        >
          <div class="flex flex-wrap items-center justify-between gap-2">
            <p class="text-sm font-bold capitalize text-slate-900 dark:text-white">
              {{ review.action.replaceAll('_', ' ') }}
            </p>
            <p class="text-xs text-slate-500">{{ new Date(review.created_at).toLocaleString() }}</p>
          </div>
          <p class="mt-1 text-xs font-normal text-slate-500">
            {{ review.reviewer_display_name }}
          </p>
          <p
            v-if="review.comment"
            class="mt-2 text-sm leading-6 text-slate-600 dark:text-slate-400"
          >
            {{ review.comment }}
          </p>
        </div>
      </div>
    </div>

    <FormDrawer
      :open="editDrawerOpen"
      :title="editingEntry ? `Edit ${editingEntry.subject_name}` : 'Edit meeting'"
      :description="
        editingEntry ? `${editingEntry.target_name} · ${editingEntry.teacher_name}` : undefined
      "
      :close-disabled="editSubmitting"
      @close="closeEntryEditor"
    >
      <div v-if="editOptionsQuery.isLoading.value" class="text-sm text-slate-500" role="status">
        Loading valid rooms and time slots…
      </div>
      <div
        v-else-if="editOptionsQuery.error.value"
        class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
        role="alert"
      >
        {{ editOptionsQuery.error.value.message }}
      </div>
      <form v-else id="schedule-entry-form" class="space-y-5" @submit="saveEntry">
        <div>
          <label for="edit-time-slot" class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >Time slot</label
          >
          <select
            id="edit-time-slot"
            v-model="editTimeSlotUuid"
            :aria-invalid="Boolean(editErrors.time_slot_uuid)"
            :aria-describedby="editErrors.time_slot_uuid ? 'edit-time-slot-error' : undefined"
            :class="
              editErrors.time_slot_uuid ? 'border-red-500 ring-1 ring-red-500' : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
          >
            <option value="" disabled>Select a time slot</option>
            <option
              v-for="slot in editOptionsQuery.data.value?.time_slots ?? []"
              :key="slot.uuid"
              :value="slot.uuid"
            >
              {{ dayLabel(slot.day_of_week) }} · {{ formatMinuteOfDay(slot.starts_at_minute) }}–{{
                formatMinuteOfDay(slot.ends_at_minute)
              }}
              · {{ slot.label }}
            </option>
          </select>
          <p v-if="editErrors.time_slot_uuid" id="edit-time-slot-error" class="form-error mt-1.5">
            {{ editErrors.time_slot_uuid }}
          </p>
        </div>
        <div>
          <label for="edit-room" class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >Room</label
          >
          <select
            id="edit-room"
            v-model="editRoomUuid"
            :aria-invalid="Boolean(editErrors.room_uuid)"
            :aria-describedby="editErrors.room_uuid ? 'edit-room-error' : undefined"
            :class="
              editErrors.room_uuid ? 'border-red-500 ring-1 ring-red-500' : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
          >
            <option value="" disabled>Select a room</option>
            <option
              v-for="room in editOptionsQuery.data.value?.rooms ?? []"
              :key="room.uuid"
              :value="room.uuid"
            >
              {{ room.code }} · {{ room.name }} · {{ room.capacity }} seats
            </option>
          </select>
          <p v-if="editErrors.room_uuid" id="edit-room-error" class="form-error mt-1.5">
            {{ editErrors.room_uuid }}
          </p>
        </div>
        <div
          v-if="workflowError"
          class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          <p>{{ workflowError }}</p>
          <p v-if="blockingEntrySummary" class="mt-1 font-bold">
            Highlighted in the grid: {{ blockingEntrySummary }}
          </p>
        </div>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton variant="secondary" :disabled="editSubmitting" @click="closeEntryEditor"
            >Cancel</BaseButton
          >
          <BaseButton
            type="submit"
            form="schedule-entry-form"
            :disabled="editSubmitting || editOptionsQuery.isLoading.value"
            >{{ editSubmitting ? 'Updating…' : 'Update' }}</BaseButton
          >
        </div>
      </template>
    </FormDrawer>

    <FormDrawer
      :open="swapDrawerOpen"
      :title="swappingEntry ? `Swap ${swappingEntry.subject_name}` : 'Swap meetings'"
      :description="
        swappingEntry
          ? `${swappingEntry.target_name} · Exchange time placements while each meeting keeps its room.`
          : undefined
      "
      :close-disabled="swapSubmitting"
      @close="closeSwapEditor"
    >
      <form id="schedule-swap-form" class="space-y-5" @submit="saveSwap">
        <div>
          <label
            for="swap-second-entry"
            class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >Meeting to exchange with</label
          >
          <select
            id="swap-second-entry"
            v-model="secondEntryUuid"
            :aria-invalid="Boolean(swapErrors.second_entry_uuid)"
            :aria-describedby="
              swapErrors.second_entry_uuid ? 'swap-second-entry-error' : 'swap-second-entry-hint'
            "
            :class="
              swapErrors.second_entry_uuid
                ? 'border-red-500 ring-1 ring-red-500'
                : 'border-slate-300'
            "
            class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
          >
            <option value="" disabled>Select another meeting</option>
            <option
              v-for="entry in swapCandidates"
              :key="entry.entry_uuid"
              :value="entry.entry_uuid"
            >
              {{ dayLabel(entry.day_of_week) }} · {{ formatMinuteOfDay(entry.starts_at_minute) }}–{{
                formatMinuteOfDay(entry.ends_at_minute)
              }}
              · {{ entry.subject_name }} · {{ entry.target_name }}
            </option>
          </select>
          <p
            v-if="swapErrors.second_entry_uuid"
            id="swap-second-entry-error"
            class="form-error mt-1.5"
          >
            {{ swapErrors.second_entry_uuid }}
          </p>
          <p v-else id="swap-second-entry-hint" class="mt-1.5 text-xs leading-5 text-slate-500">
            Both placements are validated together. The operation is rolled back if either teacher,
            class, room, shift, availability, duration, or load constraint would be violated.
          </p>
        </div>
        <div
          v-if="workflowError"
          class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          {{ workflowError }}
        </div>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton variant="secondary" :disabled="swapSubmitting" @click="closeSwapEditor"
            >Cancel</BaseButton
          >
          <BaseButton type="submit" form="schedule-swap-form" :disabled="swapSubmitting"
            >Swap meetings</BaseButton
          >
        </div>
      </template>
    </FormDrawer>

    <FormDrawer
      :open="reviewDrawerOpen"
      :title="reviewAction === 'approve' ? 'Approve schedule' : 'Request changes'"
      :description="
        reviewAction === 'approve'
          ? 'Record the approval decision for this version.'
          : 'Give the scheduler actionable revision instructions.'
      "
      :close-disabled="reviewSubmitting"
      @close="reviewDrawerOpen = false"
    >
      <form id="schedule-review-form" @submit="saveReviewDecision">
        <label for="review-comment" class="text-sm font-normal text-slate-800 dark:text-slate-200">
          Comment {{ reviewAction === 'approve' ? '(optional)' : '' }}
        </label>
        <textarea
          id="review-comment"
          v-model="reviewComment"
          rows="7"
          :aria-invalid="Boolean(reviewErrors.comment)"
          :aria-describedby="reviewErrors.comment ? 'review-comment-error' : undefined"
          :class="reviewErrors.comment ? 'border-red-500 ring-1 ring-red-500' : 'border-slate-300'"
          class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
        />
        <p v-if="reviewErrors.comment" id="review-comment-error" class="form-error mt-1.5">
          {{ reviewErrors.comment }}
        </p>
        <div
          v-if="workflowError"
          class="mt-4 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          {{ workflowError }}
        </div>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="reviewSubmitting"
            @click="reviewDrawerOpen = false"
            >Cancel</BaseButton
          >
          <BaseButton type="submit" form="schedule-review-form" :disabled="reviewSubmitting">
            {{ reviewAction === 'approve' ? 'Approve schedule' : 'Send change request' }}
          </BaseButton>
        </div>
      </template>
    </FormDrawer>

    <FormDrawer
      :open="reportDrawerOpen"
      title="Reports and version comparison"
      :description="`${reportContext.versionLabel} · ${entries.length} meetings`"
      :close-disabled="reportGenerating"
      @close="reportDrawerOpen = false"
    >
      <div class="space-y-7">
        <section aria-labelledby="report-export-title">
          <h2
            id="report-export-title"
            class="text-base font-extrabold text-slate-950 dark:text-white"
          >
            Export timetable
          </h2>
          <p class="mt-1 text-sm leading-6 text-slate-500">
            Generate a tenant-scoped copy of the selected version. Internal database identifiers are
            never included.
          </p>
          <div class="mt-4 grid gap-3 sm:grid-cols-2">
            <BaseButton variant="secondary" @click="downloadCsvReport">
              <Download :size="16" />CSV
            </BaseButton>
            <BaseButton variant="secondary" @click="downloadExcelReport">
              <FileSpreadsheet :size="16" />Excel
            </BaseButton>
            <BaseButton variant="secondary" :disabled="reportGenerating" @click="downloadPdfReport">
              <Download :size="16" />{{ reportGenerating ? 'Creating PDF…' : 'PDF' }}
            </BaseButton>
            <BaseButton variant="secondary" @click="printTimetable">
              <Printer :size="16" />Print
            </BaseButton>
          </div>
          <div
            v-if="reportError"
            class="mt-4 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
            role="alert"
          >
            {{ reportError }}
          </div>
        </section>

        <section
          class="border-t border-slate-200 pt-7 dark:border-slate-800"
          aria-labelledby="comparison-title"
        >
          <h2 id="comparison-title" class="text-base font-extrabold text-slate-950 dark:text-white">
            Compare versions
          </h2>
          <p class="mt-1 text-sm leading-6 text-slate-500">
            Compare the selected version against an earlier or later schedule using each assignment
            meeting's stable identity.
          </p>
          <form class="mt-4" @submit.prevent>
            <label
              for="comparison-version"
              class="text-sm font-normal text-slate-800 dark:text-slate-200"
            >
              Comparison version
            </label>
            <select
              id="comparison-version"
              v-model="comparisonVersionUuid"
              :aria-invalid="Boolean(reportErrors.comparison_version_uuid)"
              :aria-describedby="
                reportErrors.comparison_version_uuid ? 'comparison-version-error' : undefined
              "
              :class="
                reportErrors.comparison_version_uuid
                  ? 'border-red-500 ring-1 ring-red-500'
                  : 'border-slate-300 dark:border-slate-700'
              "
              class="mt-2 w-full rounded-lg border bg-white px-3 py-2.5 text-sm font-semibold text-slate-900 outline-none focus:border-brand-600 dark:bg-slate-900 dark:text-white"
            >
              <option value="">Select a version</option>
              <option
                v-for="version in versionsQuery.data.value?.filter(
                  (item) => item.version_uuid !== selectedVersionUuid,
                ) ?? []"
                :key="version.version_uuid"
                :value="version.version_uuid"
              >
                Version {{ version.version_number }} · {{ version.status }} ·
                {{ version.entry_count }} meetings
              </option>
            </select>
            <p
              v-if="reportErrors.comparison_version_uuid"
              id="comparison-version-error"
              class="form-error mt-1.5"
            >
              {{ reportErrors.comparison_version_uuid }}
            </p>
          </form>

          <p
            v-if="comparisonEntriesQuery.isLoading.value"
            class="mt-5 text-sm text-slate-500"
            role="status"
          >
            Loading comparison…
          </p>
          <div
            v-else-if="comparisonEntriesQuery.error.value"
            class="mt-5 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
            role="alert"
          >
            {{ comparisonEntriesQuery.error.value.message }}
          </div>
          <div v-else-if="comparison" class="mt-5 space-y-5">
            <div class="grid grid-cols-2 gap-3 sm:grid-cols-4">
              <div class="rounded-lg border border-slate-200 p-3 dark:border-slate-800">
                <p class="text-xs font-normal uppercase tracking-wide text-slate-500">Changed</p>
                <p class="mt-1 text-xl font-extrabold text-amber-700 dark:text-amber-300">
                  {{ comparison.changed }}
                </p>
              </div>
              <div class="rounded-lg border border-slate-200 p-3 dark:border-slate-800">
                <p class="text-xs font-normal uppercase tracking-wide text-slate-500">Added</p>
                <p class="mt-1 text-xl font-extrabold text-emerald-700 dark:text-emerald-300">
                  {{ comparison.added }}
                </p>
              </div>
              <div class="rounded-lg border border-slate-200 p-3 dark:border-slate-800">
                <p class="text-xs font-normal uppercase tracking-wide text-slate-500">Removed</p>
                <p class="mt-1 text-xl font-extrabold text-red-700 dark:text-red-300">
                  {{ comparison.removed }}
                </p>
              </div>
              <div class="rounded-lg border border-slate-200 p-3 dark:border-slate-800">
                <p class="text-xs font-normal uppercase tracking-wide text-slate-500">Unchanged</p>
                <p class="mt-1 text-xl font-extrabold text-slate-700 dark:text-slate-200">
                  {{ comparison.unchanged }}
                </p>
              </div>
            </div>
            <p class="text-xs font-normal text-slate-500">
              {{ comparisonVersion ? `Version ${comparisonVersion.version_number}` : 'Comparison' }}
              → {{ reportContext.versionLabel }}
            </p>
            <div
              v-if="comparison.rows.some((row) => row.status !== 'unchanged')"
              class="divide-y divide-slate-100 rounded-lg border border-slate-200 dark:divide-slate-800 dark:border-slate-800"
            >
              <article
                v-for="row in comparison.rows
                  .filter((item) => item.status !== 'unchanged')
                  .slice(0, 50)"
                :key="row.key"
                class="p-4"
              >
                <div class="flex items-start justify-between gap-3">
                  <div>
                    <p class="text-sm font-bold text-slate-950 dark:text-white">
                      {{ (row.after ?? row.before)?.subject_name }} ·
                      {{ (row.after ?? row.before)?.target_name }}
                    </p>
                    <p class="mt-1 text-xs text-slate-500">
                      {{ (row.after ?? row.before)?.teacher_name }}
                    </p>
                  </div>
                  <StatusBadge
                    :tone="
                      row.status === 'added'
                        ? 'success'
                        : row.status === 'removed'
                          ? 'danger'
                          : 'warning'
                    "
                  >
                    {{ row.status }}
                  </StatusBadge>
                </div>
                <div class="mt-3 grid gap-2 text-xs leading-5 text-slate-600 dark:text-slate-300">
                  <p><span class="font-bold">Before:</span> {{ placementLabel(row.before) }}</p>
                  <p><span class="font-bold">After:</span> {{ placementLabel(row.after) }}</p>
                </div>
              </article>
            </div>
            <p
              v-else
              class="rounded-lg bg-slate-50 p-4 text-sm text-slate-600 dark:bg-slate-900 dark:text-slate-300"
            >
              These versions have identical meeting placements.
            </p>
          </div>
        </section>
      </div>
    </FormDrawer>
  </section>
</template>
