import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendScheduleShiftSchema,
  backendScheduleTimeSlotSchema,
  type BackendScheduleShift,
  type BackendScheduleTimeSlot,
} from '../schemas/backendSchedulingInputs';

const shiftsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendScheduleShiftSchema),
});
const timeSlotsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendScheduleTimeSlotSchema),
});
const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({ uuid: z.string().uuid() }),
});
const emptyResponseSchema = z.object({ success: z.literal(true) });

function jsonRequest(body: object): RequestInit {
  return {
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  };
}

export async function listShifts(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<BackendScheduleShift[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/schedule-shifts`,
    shiftsResponseSchema,
  );
  return response.data;
}

export async function saveShift(input: {
  schoolUuid: string;
  academicTermUuid: string;
  shiftUuid: string | null;
  name: string;
  code: string;
  startsAtMinute: number;
  endsAtMinute: number;
  sectionUuids: string[];
}): Promise<string> {
  const method = input.shiftUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/academic-terms/${input.academicTermUuid}/schedule-shifts${input.shiftUuid ? `/${input.shiftUuid}` : ''}`;
  const response = await requestApi(path, mutationResponseSchema, {
    ...jsonRequest({
      name: input.name,
      code: input.code,
      starts_at_minute: input.startsAtMinute,
      ends_at_minute: input.endsAtMinute,
      section_uuids: input.sectionUuids,
    }),
    method,
  });
  return response.data.uuid;
}

export async function archiveShift(schoolUuid: string, shiftUuid: string): Promise<void> {
  await requestApi(`/schools/${schoolUuid}/schedule-shifts/${shiftUuid}`, emptyResponseSchema, {
    method: 'DELETE',
  });
}

export async function listTimeSlots(
  schoolUuid: string,
  shiftUuid: string,
): Promise<BackendScheduleTimeSlot[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/schedule-shifts/${shiftUuid}/time-slots`,
    timeSlotsResponseSchema,
  );
  return response.data;
}

export async function saveTimeSlot(input: {
  schoolUuid: string;
  shiftUuid: string;
  timeSlotUuid: string | null;
  dayOfWeek: number;
  sequence: number;
  label: string;
  startsAtMinute: number;
  endsAtMinute: number;
  slotType: 'instructional' | 'break' | 'reserved';
}): Promise<string> {
  const method = input.timeSlotUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/schedule-shifts/${input.shiftUuid}/time-slots${input.timeSlotUuid ? `/${input.timeSlotUuid}` : ''}`;
  const response = await requestApi(path, mutationResponseSchema, {
    ...jsonRequest({
      day_of_week: input.dayOfWeek,
      sequence: input.sequence,
      label: input.label,
      starts_at_minute: input.startsAtMinute,
      ends_at_minute: input.endsAtMinute,
      slot_type: input.slotType,
    }),
    method,
  });
  return response.data.uuid;
}

export async function archiveTimeSlot(schoolUuid: string, timeSlotUuid: string): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/schedule-time-slots/${timeSlotUuid}`,
    emptyResponseSchema,
    { method: 'DELETE' },
  );
}
