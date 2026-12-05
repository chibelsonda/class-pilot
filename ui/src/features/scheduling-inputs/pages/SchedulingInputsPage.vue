<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  Archive,
  CheckCircle2,
  ChevronRight,
  Gauge,
  Pencil,
  Plus,
  RefreshCw,
} from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useToast } from '@/shared/composables/useToast';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { suggestBusinessCode } from '@/shared/lib/businessCode';
import { SUPPORTED_MEETING_DURATIONS } from '@/shared/lib/schedulingDurations';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useContextStore } from '@/features/settings/stores/context';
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
  ScheduleShiftApiRow,
  ScheduleTimeSlotApiRow,
  SectionApiRow,
  SubjectApiRow,
  TeacherAvailabilityApiRow,
  TeachingAssignmentApiRow,
} from '@/shared/types/database';
import {
  assignmentFormSchema,
  availabilityFormSchema,
  minuteToTime,
  shiftFormSchema,
  teacherLoadSchema,
  timeSlotFormSchema,
  type AssignmentFormValues,
  type AvailabilityFormValues,
  type SchedulingInputKind,
  type ShiftFormValues,
  type TeacherLoadValues,
  type TimeSlotFormValues,
} from '../schemas/input';
import {
  archiveAssignment,
  archiveAvailability,
  archiveShift,
  archiveTimeSlot,
  getReadiness,
  getTeacherLoadPolicy,
  listAssignments,
  listAvailability,
  listShifts,
  listTimeSlots,
  saveAssignment,
  saveAvailability,
  saveShift,
  saveTeacherLoad,
  saveTimeSlot,
} from '../services/schedulingInputsService';

const props = defineProps<{ kind: SchedulingInputKind }>();
const context = useContextStore();
const queryClient = useQueryClient();
const toast = useToast();
const { requestConfirmation } = useConfirmationDialog();
const drawerOpen = ref(false);
const slotDrawerOpen = ref(false);
const loadDrawerOpen = ref(false);
const editingShift = ref<ScheduleShiftApiRow | null>(null);
const editingSlot = ref<ScheduleTimeSlotApiRow | null>(null);
const editingAvailability = ref<TeacherAvailabilityApiRow | null>(null);
const editingAssignment = ref<TeachingAssignmentApiRow | null>(null);
const selectedShift = ref<ScheduleShiftApiRow | null>(null);
const expandedAvailabilityTeachers = ref<string[]>([]);
const submissionError = ref<string | null>(null);
const schoolUuid = computed(() => context.activeSchoolUuid);
const schoolYearUuid = computed(() => context.activeSchoolYearUuid);
const termUuid = computed(() => context.activeTermUuid);
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canManage = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);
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
const availabilityColumns = computed(() => [
  { key: 'teacher', label: 'Teacher' },
  { key: 'day', label: 'Day' },
  { key: 'time', label: 'Time' },
  { key: 'type', label: 'Window type' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);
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
const readinessColumns = [
  { key: 'code', label: 'Check' },
  { key: 'message', label: 'Message' },
  { key: 'severity', label: 'Severity' },
] as const;
const days = [
  { value: 1, label: 'Monday' },
  { value: 2, label: 'Tuesday' },
  { value: 3, label: 'Wednesday' },
  { value: 4, label: 'Thursday' },
  { value: 5, label: 'Friday' },
  { value: 6, label: 'Saturday' },
];

const copy = computed(() => {
  const definitions = {
    shifts: {
      title: 'Shifts and time slots',
      singular: 'shift',
      description: 'Assign sections to school shifts and configure non-overlapping weekly periods.',
    },
    availability: {
      title: 'Teacher availability',
      singular: 'availability window',
      description:
        'Define available, unavailable, and preferred teaching windows for the active term.',
    },
    assignments: {
      title: 'Teaching assignments',
      singular: 'teaching assignment',
      description:
        'Connect teachers, subjects, sections or learning groups, and instructional minutes.',
    },
    readiness: {
      title: 'Scheduling readiness',
      singular: 'readiness check',
      description: 'Resolve blocking data issues before schedule generation begins.',
    },
  } as const;
  return definitions[props.kind];
});

const shiftsQuery = useQuery({
  queryKey: computed(() => ['schedule-shifts', schoolUuid.value, termUuid.value]),
  queryFn: () => listShifts(schoolUuid.value ?? '', termUuid.value ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value && props.kind === 'shifts')),
});
const slotsQuery = useQuery({
  queryKey: computed(() => ['schedule-time-slots', schoolUuid.value, selectedShift.value?.uuid]),
  queryFn: () => listTimeSlots(schoolUuid.value ?? '', selectedShift.value?.uuid ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && selectedShift.value)),
});
const availabilityQuery = useQuery({
  queryKey: computed(() => ['teacher-availability', schoolUuid.value, termUuid.value]),
  queryFn: () => listAvailability(schoolUuid.value ?? '', termUuid.value ?? ''),
  enabled: computed(() =>
    Boolean(schoolUuid.value && termUuid.value && props.kind === 'availability'),
  ),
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
const assignmentsQuery = useQuery({
  queryKey: computed(() => ['teaching-assignments', schoolUuid.value, termUuid.value]),
  queryFn: () => listAssignments(schoolUuid.value ?? '', termUuid.value ?? ''),
  enabled: computed(() =>
    Boolean(schoolUuid.value && termUuid.value && props.kind === 'assignments'),
  ),
});
const readinessQuery = useQuery({
  queryKey: computed(() => ['scheduling-readiness', schoolUuid.value, termUuid.value]),
  queryFn: () => getReadiness(schoolUuid.value ?? '', termUuid.value ?? ''),
  enabled: computed(() =>
    Boolean(
      schoolUuid.value &&
      termUuid.value &&
      (props.kind === 'readiness' || props.kind === 'assignments'),
    ),
  ),
});
const loadPolicyQuery = useQuery({
  queryKey: computed(() => ['teacher-load-policy', schoolUuid.value]),
  queryFn: () => getTeacherLoadPolicy(schoolUuid.value ?? ''),
  enabled: computed(() => Boolean(schoolUuid.value && canManage.value)),
});

const teachersQuery = useQuery({
  queryKey: computed(() => ['scheduling-teacher-options', schoolUuid.value]),
  queryFn: () => listTeachers({ school_uuid: schoolUuid.value ?? '', page: 1, page_size: 100 }),
  enabled: computed(() =>
    Boolean(
      schoolUuid.value &&
      (props.kind === 'availability' || props.kind === 'assignments' || loadDrawerOpen.value),
    ),
  ),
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
  enabled: computed(() => Boolean(schoolUuid.value && props.kind === 'assignments')),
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
  enabled: computed(() => Boolean(schoolUuid.value && props.kind === 'assignments')),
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
  enabled: computed(() =>
    Boolean(schoolUuid.value && termUuid.value && props.kind === 'assignments'),
  ),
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

function loadDefaults(): TeacherLoadValues {
  return {
    teacher_uuid: '',
    max_daily_minutes: 360,
    max_weekly_minutes: 1800,
    policy_applies: loadPolicyQuery.data.value?.policy_applies ?? true,
    overload_authorization_reference: '',
  };
}
const loadForm = useForm({
  validationSchema: toTypedSchema(teacherLoadSchema),
  initialValues: loadDefaults(),
});
const [loadTeacher] = loadForm.defineField('teacher_uuid');
const [maxDailyMinutes] = loadForm.defineField('max_daily_minutes');
const [maxWeeklyMinutes] = loadForm.defineField('max_weekly_minutes');
const [overloadAuthorizationReference] = loadForm.defineField('overload_authorization_reference');
const loadPolicy = computed(() => loadPolicyQuery.data.value);
const overloadRequested = computed(
  () =>
    Boolean(loadPolicy.value?.policy_applies) &&
    (Number(maxDailyMinutes.value) > (loadPolicy.value?.ordinary_daily_minutes ?? 360) ||
      Number(maxWeeklyMinutes.value) > (loadPolicy.value?.ordinary_weekly_minutes ?? 1800)),
);
const maximumDailyMinutes = computed(() =>
  loadPolicy.value?.policy_applies ? loadPolicy.value.overload_daily_ceiling_minutes : 1440,
);
const maximumWeeklyMinutes = computed(() =>
  loadPolicy.value?.policy_applies ? loadPolicy.value.overload_weekly_ceiling_minutes : 10000,
);

watch(
  () => loadPolicy.value?.policy_applies,
  (policyApplies) => {
    if (loadDrawerOpen.value && policyApplies !== undefined) {
      loadForm.setFieldValue('policy_applies', policyApplies);
    }
  },
);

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

function openCreate(): void {
  submissionError.value = null;
  editingShift.value = null;
  editingAvailability.value = null;
  editingAssignment.value = null;
  if (props.kind === 'shifts') {
    shiftCodeWasEdited.value = false;
    shiftForm.resetForm({ values: shiftDefaults() });
  }
  if (props.kind === 'availability') availabilityForm.resetForm({ values: availabilityDefaults() });
  if (props.kind === 'assignments') assignmentForm.resetForm({ values: assignmentDefaults() });
  drawerOpen.value = true;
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
function closeDrawer(): void {
  drawerOpen.value = false;
  editingShift.value = null;
  editingAvailability.value = null;
  editingAssignment.value = null;
  submissionError.value = null;
}

const submitShift = shiftForm.handleSubmit(async (values) => {
  if (!schoolUuid.value || !termUuid.value) return;
  try {
    submissionError.value = null;
    await saveShift(schoolUuid.value, termUuid.value, editingShift.value?.uuid ?? null, values);
    toast.success('Schedule shift saved.');
    closeDrawer();
    await queryClient.invalidateQueries({ queryKey: ['schedule-shifts'] });
    await queryClient.invalidateQueries({ queryKey: ['scheduling-readiness'] });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The shift could not be saved.';
  }
});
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
    await queryClient.invalidateQueries({ queryKey: ['teacher-availability'] });
    await queryClient.invalidateQueries({ queryKey: ['scheduling-readiness'] });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The availability window could not be saved.';
  }
});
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
    await queryClient.invalidateQueries({ queryKey: ['teaching-assignments'] });
    await queryClient.invalidateQueries({ queryKey: ['scheduling-readiness'] });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The teaching assignment could not be saved.';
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
    await queryClient.invalidateQueries({ queryKey: ['schedule-time-slots'] });
    await queryClient.invalidateQueries({ queryKey: ['schedule-shifts'] });
    await queryClient.invalidateQueries({ queryKey: ['scheduling-readiness'] });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The time slot could not be saved.';
  }
});

function openLoadDrawer(): void {
  submissionError.value = null;
  loadForm.resetForm({ values: loadDefaults() });
  loadDrawerOpen.value = true;
}
function closeLoadDrawer(): void {
  loadDrawerOpen.value = false;
  submissionError.value = null;
}
const submitLoad = loadForm.handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  try {
    submissionError.value = null;
    await saveTeacherLoad(schoolUuid.value, values);
    toast.success('Teacher load limits updated.');
    closeLoadDrawer();
    await queryClient.invalidateQueries({ queryKey: ['scheduling-readiness'] });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The teacher load limits could not be saved.';
  }
});

async function confirmArchive(
  type: 'shift' | 'slot' | 'availability' | 'assignment',
  uuid: string,
): Promise<void> {
  if (!schoolUuid.value) return;
  const confirmed = await requestConfirmation({
    title: 'Archive this record?',
    message: 'Historical references will be preserved.',
    confirmLabel: 'Archive',
    tone: 'danger',
  });
  if (!confirmed) return;
  try {
    if (type === 'shift') await archiveShift(schoolUuid.value, uuid);
    if (type === 'slot') await archiveTimeSlot(schoolUuid.value, uuid);
    if (type === 'availability') await archiveAvailability(schoolUuid.value, uuid);
    if (type === 'assignment') await archiveAssignment(schoolUuid.value, uuid);
    toast.success('Record archived.');
    await queryClient.invalidateQueries({ queryKey: ['schedule-shifts'] });
    await queryClient.invalidateQueries({ queryKey: ['schedule-time-slots'] });
    await queryClient.invalidateQueries({ queryKey: ['teacher-availability'] });
    await queryClient.invalidateQueries({ queryKey: ['teaching-assignments'] });
    await queryClient.invalidateQueries({ queryKey: ['scheduling-readiness'] });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The record could not be archived.';
  }
}

const activeQuery = computed(() => {
  if (props.kind === 'shifts') return shiftsQuery;
  if (props.kind === 'availability') return availabilityQuery;
  if (props.kind === 'assignments') return assignmentsQuery;
  return readinessQuery;
});
const readinessErrors = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'error').length ?? 0,
);
const readinessWarnings = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'warning').length ?? 0,
);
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
  if (drawerOpen.value && props.kind === 'assignments' && !editingAssignment.value)
    targetUuid.value = '';
});
watch(
  () => [props.kind, schoolUuid.value, termUuid.value],
  () => {
    drawerOpen.value = false;
    slotDrawerOpen.value = false;
    loadDrawerOpen.value = false;
    selectedShift.value = null;
    expandedAvailabilityTeachers.value = [];
    submissionError.value = null;
  },
);
</script>

<template>
  <section :aria-labelledby="`${kind}-title`">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Scheduling inputs</p>
        <h1 :id="`${kind}-title`" class="text-3xl font-bold text-slate-950 dark:text-white">
          {{ copy.title }}
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          {{ copy.description }}
        </p>
      </div>
      <div class="flex flex-wrap gap-2">
        <BaseButton
          v-if="kind === 'readiness'"
          variant="secondary"
          @click="readinessQuery.refetch()"
          ><RefreshCw :size="16" />Run checks</BaseButton
        >
        <BaseButton
          v-if="kind === 'assignments' && canManage"
          variant="secondary"
          @click="openLoadDrawer"
          ><Gauge :size="16" />Load limits</BaseButton
        >
        <BaseButton v-if="kind !== 'readiness' && canManage" @click="openCreate"
          ><Plus :size="17" />Add {{ copy.singular }}</BaseButton
        >
      </div>
    </div>

    <div
      v-if="!termUuid"
      class="mt-8 rounded-xl border border-amber-200 bg-amber-50 p-5 text-sm text-amber-900"
      role="alert"
    >
      Activate an academic term before configuring scheduling inputs.
    </div>
    <p
      v-if="submissionError"
      class="mt-6 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
      role="alert"
    >
      {{ submissionError }}
    </p>

    <div v-if="termUuid" class="mt-8">
      <div
        v-if="activeQuery.isLoading.value"
        class="rounded-xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
      >
        Loading {{ copy.title.toLowerCase() }}…
      </div>
      <div
        v-else-if="activeQuery.error.value"
        class="rounded-lg border border-red-200 bg-red-50 p-4 text-sm text-red-700"
        role="alert"
      >
        {{ activeQuery.error.value.message }}
      </div>

      <template v-else-if="kind === 'shifts'">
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
                  @select="confirmArchive('shift', shift.uuid)"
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
                    @select="confirmArchive('slot', slot.uuid)"
                  />
                </TableActionMenu>
              </td>
            </tr>
          </DataTable>
          <p
            v-else
            class="mt-5 rounded-lg bg-slate-50 p-4 text-sm text-slate-500 dark:bg-slate-950"
          >
            Select “Add time slot” to define instructional periods and breaks.
          </p>
        </section>
      </template>

      <template v-else-if="kind === 'availability'">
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
                  <StatusBadge
                    :tone="availabilityTone(window.availability_type)"
                    class="capitalize"
                  >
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
                      @select="confirmArchive('availability', window.uuid)"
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
      </template>

      <template v-else-if="kind === 'assignments'">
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
                  @select="confirmArchive('assignment', assignment.uuid)"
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
      </template>

      <template v-else>
        <div class="grid gap-4 sm:grid-cols-3">
          <div
            class="rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
          >
            <p class="text-sm font-normal text-slate-500">Blocking errors</p>
            <p class="mt-3 text-3xl font-bold text-red-700">{{ readinessErrors }}</p>
          </div>
          <div
            class="rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
          >
            <p class="text-sm font-normal text-slate-500">Warnings</p>
            <p class="mt-3 text-3xl font-bold text-amber-700">{{ readinessWarnings }}</p>
          </div>
          <div
            class="rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
          >
            <p class="text-sm font-normal text-slate-500">Status</p>
            <div class="mt-3">
              <StatusBadge :tone="readinessErrors ? 'danger' : 'success'">{{
                readinessErrors ? 'Not ready' : 'Ready to generate'
              }}</StatusBadge>
            </div>
          </div>
        </div>
        <DataTable
          v-if="readinessQuery.data.value?.length"
          class="mt-6"
          caption="Scheduling readiness checks"
          :columns="readinessColumns"
          :total-label="`${readinessQuery.data.value.length} check${readinessQuery.data.value.length === 1 ? '' : 's'}`"
        >
          <tr
            v-for="diagnostic in readinessQuery.data.value"
            :key="`${diagnostic.code}-${diagnostic.entity_uuid}`"
          >
            <td class="px-5 py-4 font-semibold capitalize text-slate-900 dark:text-white">
              {{ diagnostic.code.replaceAll('_', ' ') }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ diagnostic.message }}
            </td>
            <td class="px-5 py-4">
              <StatusBadge :tone="diagnostic.severity === 'error' ? 'danger' : 'warning'">
                {{ diagnostic.severity }}
              </StatusBadge>
            </td>
          </tr>
        </DataTable>
        <div
          v-else
          class="mt-6 flex items-center gap-3 rounded-xl border border-emerald-200 bg-emerald-50 p-5 text-emerald-900"
        >
          <CheckCircle2 :size="22" />
          <div>
            <p class="font-semibold">All current readiness checks passed.</p>
            <p class="mt-1 text-sm">Inputs can now be converted into a solver snapshot.</p>
          </div>
        </div>
      </template>
    </div>

    <FormDrawer
      :open="drawerOpen"
      :title="`${editingShift || editingAvailability || editingAssignment ? 'Edit' : 'Add'} ${copy.singular}`"
      :description="`Configuration applies to ${context.activeSchool?.academic_term_name ?? 'the active term'}.`"
      :close-disabled="
        shiftForm.isSubmitting.value ||
        availabilityForm.isSubmitting.value ||
        assignmentForm.isSubmitting.value
      "
      @close="closeDrawer"
    >
      <form v-if="kind === 'shifts'" class="space-y-5" @submit="submitShift">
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

      <form v-else-if="kind === 'availability'" class="space-y-5" @submit="submitAvailability">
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

      <form v-else class="space-y-5" @submit="submitAssignment">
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
            Saved-term readiness checks are unavailable. You can still review the assignment fields,
            but run readiness checks again before generating a schedule.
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
                  ? 'border-red-200 bg-red-50 text-red-800'
                  : 'border-amber-200 bg-amber-50 text-amber-900'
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
            <option v-for="day in days" :key="day.value" :value="day.value">{{ day.label }}</option>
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

    <FormDrawer
      :open="loadDrawerOpen"
      title="Teacher load limits"
      description="Set maximum scheduled instructional minutes for readiness checks and solver constraints."
      :close-disabled="loadForm.isSubmitting.value"
      @close="closeLoadDrawer"
      ><form class="space-y-5" @submit="submitLoad">
        <AppAlert v-if="loadPolicyQuery.error.value" tone="danger" role="alert">
          {{ loadPolicyQuery.error.value.message }}
        </AppAlert>
        <AppAlert v-else-if="loadPolicy?.policy_applies" title="Reviewed DepEd workload policy">
          Ordinary classroom teaching is limited to
          {{ loadPolicy.ordinary_daily_minutes }} minutes per day and
          {{ loadPolicy.ordinary_weekly_minutes.toLocaleString() }} minutes per week. An approved
          overload may raise this only to {{ loadPolicy.overload_daily_ceiling_minutes }} minutes
          per day and {{ loadPolicy.overload_weekly_ceiling_minutes.toLocaleString() }} minutes per
          week.
          <a
            :href="loadPolicy.source_url"
            class="ml-1 font-semibold underline underline-offset-2"
            target="_blank"
            rel="noreferrer"
            >Review {{ loadPolicy.source_reference }}</a
          >.
        </AppAlert>
        <AppAlert v-else-if="loadPolicy" title="School-defined workload policy">
          The reviewed DepEd public-school workload envelope does not automatically apply to this
          school type. Configure limits according to the school's approved policy.
        </AppAlert>
        <label class="block"
          ><span class="form-label">Teacher</span
          ><select
            id="teacher-load-teacher"
            v-model="loadTeacher"
            class="form-input"
            :aria-invalid="Boolean(loadForm.errors.value.teacher_uuid)"
            :aria-describedby="
              loadForm.errors.value.teacher_uuid ? 'teacher-load-teacher-error' : undefined
            "
          >
            <option value="" disabled>Select a teacher</option>
            <option
              v-for="teacher in teachersQuery.data.value?.teachers ?? []"
              :key="teacher.uuid"
              :value="teacher.uuid"
            >
              {{ teacher.last_name }}, {{ teacher.first_name }}
            </option></select
          ><span
            v-if="loadForm.errors.value.teacher_uuid"
            id="teacher-load-teacher-error"
            class="form-error"
            >{{ loadForm.errors.value.teacher_uuid }}</span
          ></label
        ><label class="block"
          ><span class="form-label">Maximum daily minutes</span
          ><input
            id="teacher-max-daily-minutes"
            v-model="maxDailyMinutes"
            type="number"
            min="30"
            :max="maximumDailyMinutes"
            class="form-input"
            :aria-invalid="Boolean(loadForm.errors.value.max_daily_minutes)"
            :aria-describedby="
              loadForm.errors.value.max_daily_minutes
                ? 'teacher-max-daily-minutes-error'
                : undefined
            "
          /><span
            v-if="loadForm.errors.value.max_daily_minutes"
            id="teacher-max-daily-minutes-error"
            class="form-error"
            >{{ loadForm.errors.value.max_daily_minutes }}</span
          ></label
        ><label class="block"
          ><span class="form-label">Maximum weekly minutes</span
          ><input
            id="teacher-max-weekly-minutes"
            v-model="maxWeeklyMinutes"
            type="number"
            min="30"
            :max="maximumWeeklyMinutes"
            class="form-input"
            :aria-invalid="Boolean(loadForm.errors.value.max_weekly_minutes)"
            :aria-describedby="
              loadForm.errors.value.max_weekly_minutes
                ? 'teacher-max-weekly-minutes-error'
                : undefined
            "
          /><span
            v-if="loadForm.errors.value.max_weekly_minutes"
            id="teacher-max-weekly-minutes-error"
            class="form-error"
            >{{ loadForm.errors.value.max_weekly_minutes }}</span
          ></label
        ><label v-if="overloadRequested" class="block"
          ><span class="form-label">Approved overload authorization reference</span
          ><textarea
            id="teacher-overload-authorization-reference"
            v-model="overloadAuthorizationReference"
            rows="3"
            maxlength="250"
            class="form-input"
            :aria-invalid="Boolean(loadForm.errors.value.overload_authorization_reference)"
            :aria-describedby="
              loadForm.errors.value.overload_authorization_reference
                ? 'teacher-overload-authorization-reference-error'
                : 'teacher-overload-authorization-reference-help'
            "
          ></textarea
          ><span
            id="teacher-overload-authorization-reference-help"
            class="mt-1 block text-xs leading-5 text-slate-500 dark:text-slate-400"
            >Enter the approved memorandum, designation, or other auditable authorization. Do not
            include salary or sensitive personnel details.</span
          ><span
            v-if="loadForm.errors.value.overload_authorization_reference"
            id="teacher-overload-authorization-reference-error"
            class="form-error"
            >{{ loadForm.errors.value.overload_authorization_reference }}</span
          ></label
        >
        <div v-if="submissionError" class="form-error" role="alert">{{ submissionError }}</div>
        <div class="form-drawer-actions pt-3">
          <BaseButton
            variant="secondary"
            :disabled="loadForm.isSubmitting.value"
            @click="closeLoadDrawer"
            >Cancel</BaseButton
          ><BaseButton type="submit" :disabled="loadForm.isSubmitting.value">{{
            loadForm.isSubmitting.value ? 'Updating…' : 'Update'
          }}</BaseButton>
        </div>
      </form></FormDrawer
    >
  </section>
</template>
