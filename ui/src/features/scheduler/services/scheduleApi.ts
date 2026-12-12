import { z } from 'zod';
import type { ScheduleEntry, SchedulingProblem } from '@/engine/domain/types';
import { schedulingProblemSchema } from '@/engine/domain/schema';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendScheduleEditOptionsSchema,
  backendScheduleEntrySchema,
  backendScheduleVersionSchema,
  savedBrowserScheduleSchema,
  type SavedBrowserSchedule,
  type BackendScheduleEditOptions,
  type BackendScheduleEntry,
  type BackendScheduleVersion,
} from '../schemas/backendSchedules';

const versionsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendScheduleVersionSchema),
});
const entriesResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendScheduleEntrySchema),
});
const editOptionsResponseSchema = z.object({
  success: z.literal(true),
  data: backendScheduleEditOptionsSchema,
});
const schedulingProblemResponseSchema = z.object({
  success: z.literal(true),
  data: schedulingProblemSchema,
});
const savedBrowserScheduleResponseSchema = z.object({
  success: z.literal(true),
  data: savedBrowserScheduleSchema,
});

export async function listScheduleVersions(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<BackendScheduleVersion[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/schedule-versions`,
    versionsResponseSchema,
  );
  return response.data;
}

export async function getScheduleEntries(
  schoolUuid: string,
  scheduleVersionUuid: string,
): Promise<BackendScheduleEntry[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/schedule-versions/${scheduleVersionUuid}/entries`,
    entriesResponseSchema,
  );
  return response.data;
}

export async function getSchedulingProblem(
  schoolUuid: string,
  academicTermUuid: string,
  seed: number,
  timeLimitMs: number,
): Promise<SchedulingProblem> {
  const params = new URLSearchParams({ seed: String(seed), time_limit_ms: String(timeLimitMs) });
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/scheduling-problem?${params.toString()}`,
    schedulingProblemResponseSchema,
  );
  return response.data;
}

export async function saveGeneratedSchedule(
  schoolUuid: string,
  academicTermUuid: string,
  seed: number,
  idempotencyKey: string,
  entries: ScheduleEntry[],
  inputRevision?: number,
): Promise<SavedBrowserSchedule> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/browser-draft`,
    savedBrowserScheduleResponseSchema,
    {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        idempotency_key: idempotencyKey,
        expected_meeting_count: entries.length,
        seed,
        input_revision: inputRevision,
        entries: entries.map((entry) => ({
          assignment_uuid: entry.assignment_uuid,
          meeting_index: entry.meeting_index,
          time_slot_uuid: entry.time_slot_uuid,
          time_slot_uuids: entry.time_slot_uuids,
          room_uuid: entry.room_uuid,
          is_locked: entry.is_locked,
        })),
      }),
    },
  );
  return response.data;
}

export async function getScheduleEntryEditOptions(
  schoolUuid: string,
  scheduleVersionUuid: string,
  entryUuid: string,
): Promise<BackendScheduleEditOptions> {
  const response = await requestApi(
    `/schools/${schoolUuid}/schedule-versions/${scheduleVersionUuid}/entries/${entryUuid}/edit-options`,
    editOptionsResponseSchema,
  );
  return response.data;
}
