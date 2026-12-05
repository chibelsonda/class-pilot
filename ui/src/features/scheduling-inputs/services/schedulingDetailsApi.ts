import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendTeacherAvailabilitySchema,
  backendTeacherLoadLimitsSchema,
  backendTeacherLoadPolicySchema,
  backendTeachingAssignmentSchema,
  type BackendTeacherAvailability,
  type BackendTeacherLoadLimits,
  type BackendTeacherLoadPolicy,
  type BackendTeachingAssignment,
} from '../schemas/backendSchedulingDetails';

const availabilityResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendTeacherAvailabilitySchema),
});
const assignmentsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendTeachingAssignmentSchema),
});
const policyResponseSchema = z.object({
  success: z.literal(true),
  data: backendTeacherLoadPolicySchema,
});
const limitsResponseSchema = z.object({
  success: z.literal(true),
  data: backendTeacherLoadLimitsSchema,
});
const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({ uuid: z.string().uuid() }),
});
const emptyResponseSchema = z.object({ success: z.literal(true) });

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listAvailability(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<BackendTeacherAvailability[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/teacher-availability`,
    availabilityResponseSchema,
  );
  return response.data;
}

export async function saveAvailability(input: {
  schoolUuid: string;
  academicTermUuid: string;
  availabilityUuid: string | null;
  teacherUuid: string;
  dayOfWeek: number;
  startsAtMinute: number;
  endsAtMinute: number;
  availabilityType: 'available' | 'unavailable' | 'preferred';
  note: string;
}): Promise<string> {
  const method = input.availabilityUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/academic-terms/${input.academicTermUuid}/teacher-availability${input.availabilityUuid ? `/${input.availabilityUuid}` : ''}`;
  const response = await requestApi(path, mutationResponseSchema, {
    ...jsonRequest({
      teacher_uuid: input.teacherUuid,
      day_of_week: input.dayOfWeek,
      starts_at_minute: input.startsAtMinute,
      ends_at_minute: input.endsAtMinute,
      availability_type: input.availabilityType,
      note: input.note,
    }),
    method,
  });
  return response.data.uuid;
}

export async function archiveAvailability(
  schoolUuid: string,
  availabilityUuid: string,
): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/teacher-availability/${availabilityUuid}`,
    emptyResponseSchema,
    { method: 'DELETE' },
  );
}

export async function listAssignments(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<BackendTeachingAssignment[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/teaching-assignments`,
    assignmentsResponseSchema,
  );
  return response.data;
}

export async function saveAssignment(input: {
  schoolUuid: string;
  academicTermUuid: string;
  assignmentUuid: string | null;
  teacherUuid: string;
  subjectUuid: string;
  targetType: 'section' | 'learning_group';
  targetUuid: string;
  meetingsPerWeek: number;
  meetingDurationMinutes: number;
  requiredInstructionalMinutes: number;
  consecutivePeriods: number;
  requiredRoomType: string;
  preferredRoomUuid: string | null;
  isLocked: boolean;
}): Promise<string> {
  const method = input.assignmentUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/academic-terms/${input.academicTermUuid}/teaching-assignments${input.assignmentUuid ? `/${input.assignmentUuid}` : ''}`;
  const response = await requestApi(path, mutationResponseSchema, {
    ...jsonRequest({
      teacher_uuid: input.teacherUuid,
      subject_uuid: input.subjectUuid,
      target_type: input.targetType,
      target_uuid: input.targetUuid,
      meetings_per_week: input.meetingsPerWeek,
      meeting_duration_minutes: input.meetingDurationMinutes,
      required_instructional_minutes: input.requiredInstructionalMinutes,
      consecutive_periods: input.consecutivePeriods,
      required_room_type: input.requiredRoomType,
      preferred_room_uuid: input.preferredRoomUuid,
      is_locked: input.isLocked,
    }),
    method,
  });
  return response.data.uuid;
}

export async function archiveAssignment(schoolUuid: string, assignmentUuid: string): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/teaching-assignments/${assignmentUuid}`,
    emptyResponseSchema,
    { method: 'DELETE' },
  );
}

export async function getTeacherLoadPolicy(schoolUuid: string): Promise<BackendTeacherLoadPolicy> {
  const response = await requestApi(
    `/schools/${schoolUuid}/teacher-load-policy`,
    policyResponseSchema,
  );
  return response.data;
}

export async function saveTeacherLoad(input: {
  schoolUuid: string;
  teacherUuid: string;
  maxDailyMinutes: number;
  maxWeeklyMinutes: number;
  overloadAuthorizationReference: string;
}): Promise<BackendTeacherLoadLimits> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/teachers/${input.teacherUuid}/load-limits`,
    limitsResponseSchema,
    {
      method: 'PUT',
      ...jsonRequest({
        max_daily_minutes: input.maxDailyMinutes,
        max_weekly_minutes: input.maxWeeklyMinutes,
        overload_authorization_reference: input.overloadAuthorizationReference,
      }),
    },
  );
  return response.data;
}
