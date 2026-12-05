import { suggestBusinessCode } from '@/shared/lib/businessCode';
import type {
  ScheduleShiftApiRow,
  ScheduleTimeSlotApiRow,
  SchedulingReadinessApiRow,
  TeacherLoadPolicyApiRow,
  TeacherAvailabilityApiRow,
  TeachingAssignmentApiRow,
} from '@/shared/types/database';
import {
  assignmentFormSchema,
  availabilityFormSchema,
  shiftFormSchema,
  teacherLoadSchema,
  timeSlotFormSchema,
  timeToMinute,
  type AssignmentFormValues,
  type AvailabilityFormValues,
  type ShiftFormValues,
  type TeacherLoadValues,
  type TimeSlotFormValues,
} from '../schemas/input';
import * as readinessApi from './readinessApi';
import * as schedulingInputsApi from './schedulingInputsApi';
import * as schedulingDetailsApi from './schedulingDetailsApi';

export async function listShifts(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<ScheduleShiftApiRow[]> {
  return schedulingInputsApi.listShifts(schoolUuid, academicTermUuid);
}

export async function saveShift(
  schoolUuid: string,
  academicTermUuid: string,
  shiftUuid: string | null,
  rawValues: ShiftFormValues,
): Promise<void> {
  const values = shiftFormSchema.parse(rawValues);
  await schedulingInputsApi.saveShift({
    schoolUuid,
    academicTermUuid,
    shiftUuid,
    name: values.name,
    code: values.code || suggestBusinessCode(values.name, 30),
    startsAtMinute: timeToMinute(values.starts_at),
    endsAtMinute: timeToMinute(values.ends_at),
    sectionUuids: values.section_uuids,
  });
}

export async function archiveShift(schoolUuid: string, shiftUuid: string): Promise<void> {
  await schedulingInputsApi.archiveShift(schoolUuid, shiftUuid);
}

export async function listTimeSlots(
  schoolUuid: string,
  shiftUuid: string,
): Promise<ScheduleTimeSlotApiRow[]> {
  return schedulingInputsApi.listTimeSlots(schoolUuid, shiftUuid);
}

export async function saveTimeSlot(
  schoolUuid: string,
  shiftUuid: string,
  timeSlotUuid: string | null,
  rawValues: TimeSlotFormValues,
): Promise<void> {
  const values = timeSlotFormSchema.parse(rawValues);
  await schedulingInputsApi.saveTimeSlot({
    schoolUuid,
    shiftUuid,
    timeSlotUuid,
    dayOfWeek: values.day_of_week,
    sequence: values.sequence,
    label: values.label,
    startsAtMinute: timeToMinute(values.starts_at),
    endsAtMinute: timeToMinute(values.ends_at),
    slotType: values.slot_type,
  });
}

export async function archiveTimeSlot(schoolUuid: string, timeSlotUuid: string): Promise<void> {
  await schedulingInputsApi.archiveTimeSlot(schoolUuid, timeSlotUuid);
}

export async function listAvailability(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<TeacherAvailabilityApiRow[]> {
  return schedulingDetailsApi.listAvailability(schoolUuid, academicTermUuid);
}

export async function saveAvailability(
  schoolUuid: string,
  academicTermUuid: string,
  availabilityUuid: string | null,
  rawValues: AvailabilityFormValues,
): Promise<void> {
  const values = availabilityFormSchema.parse(rawValues);
  await schedulingDetailsApi.saveAvailability({
    schoolUuid,
    academicTermUuid,
    availabilityUuid,
    teacherUuid: values.teacher_uuid,
    dayOfWeek: values.day_of_week,
    startsAtMinute: timeToMinute(values.starts_at),
    endsAtMinute: timeToMinute(values.ends_at),
    availabilityType: values.availability_type,
    note: values.note,
  });
}

export async function archiveAvailability(
  schoolUuid: string,
  availabilityUuid: string,
): Promise<void> {
  await schedulingDetailsApi.archiveAvailability(schoolUuid, availabilityUuid);
}

export async function listAssignments(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<TeachingAssignmentApiRow[]> {
  return schedulingDetailsApi.listAssignments(schoolUuid, academicTermUuid);
}

export async function saveAssignment(
  schoolUuid: string,
  academicTermUuid: string,
  assignmentUuid: string | null,
  rawValues: AssignmentFormValues,
): Promise<void> {
  const values = assignmentFormSchema.parse(rawValues);
  await schedulingDetailsApi.saveAssignment({
    schoolUuid,
    academicTermUuid,
    assignmentUuid,
    teacherUuid: values.teacher_uuid,
    subjectUuid: values.subject_uuid,
    targetType: values.target_type,
    targetUuid: values.target_uuid,
    meetingsPerWeek: values.meetings_per_week,
    meetingDurationMinutes: values.meeting_duration_minutes,
    requiredInstructionalMinutes: values.required_instructional_minutes,
    consecutivePeriods: values.consecutive_periods,
    requiredRoomType: values.required_room_type,
    preferredRoomUuid: values.preferred_room_uuid,
    isLocked: values.is_locked,
  });
}

export async function archiveAssignment(schoolUuid: string, assignmentUuid: string): Promise<void> {
  await schedulingDetailsApi.archiveAssignment(schoolUuid, assignmentUuid);
}

export async function saveTeacherLoad(
  schoolUuid: string,
  rawValues: TeacherLoadValues,
): Promise<void> {
  const values = teacherLoadSchema.parse(rawValues);
  await schedulingDetailsApi.saveTeacherLoad({
    schoolUuid,
    teacherUuid: values.teacher_uuid,
    maxDailyMinutes: values.max_daily_minutes,
    maxWeeklyMinutes: values.max_weekly_minutes,
    overloadAuthorizationReference: values.overload_authorization_reference,
  });
}

export async function getTeacherLoadPolicy(schoolUuid: string): Promise<TeacherLoadPolicyApiRow> {
  return schedulingDetailsApi.getTeacherLoadPolicy(schoolUuid);
}

export async function getReadiness(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<SchedulingReadinessApiRow[]> {
  return readinessApi.getReadiness(schoolUuid, academicTermUuid);
}
