import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendScheduleEditHistorySchema,
  backendScheduleEditOptionsSchema,
  backendScheduleReviewSchema,
  backendScheduleWorkflowSchema,
  type BackendScheduleEditHistory,
  type BackendScheduleReview,
  type BackendScheduleWorkflow,
} from '@/features/scheduler/schemas/backendSchedules';

const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({
    entry_uuid: z.string().uuid(),
    revision: z.number().int(),
    operation_uuid: z.string().uuid().nullable().optional(),
  }),
});
const swapResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({
    first_entry_uuid: z.string().uuid(),
    second_entry_uuid: z.string().uuid(),
    revision: z.number().int(),
    operation_uuid: z.string().uuid(),
  }),
});
const restoreResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({
    operation_uuid: z.string().uuid(),
    operation_type: z.enum(['move', 'swap']),
    revision: z.number().int(),
    direction: z.enum(['undo', 'redo']),
  }),
});
const historyResponseSchema = z.object({
  success: z.literal(true),
  data: backendScheduleEditHistorySchema,
});
const reviewsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendScheduleReviewSchema),
});
const workflowResponseSchema = z.object({
  success: z.literal(true),
  data: backendScheduleWorkflowSchema,
});
const editOptionsResponseSchema = z.object({
  success: z.literal(true),
  data: backendScheduleEditOptionsSchema,
});

export async function validateScheduleDraft(input: {
  schoolUuid: string;
  scheduleVersionUuid: string;
  expectedRevision: number;
}): Promise<BackendScheduleWorkflow> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/schedule-versions/${input.scheduleVersionUuid}/validate-draft`,
    workflowResponseSchema,
    { method: 'POST', ...jsonRequest({ expected_revision: input.expectedRevision }) },
  );
  return response.data;
}

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function updateScheduleEntry(input: {
  schoolUuid: string;
  scheduleVersionUuid: string;
  expectedRevision: number;
  entryUuid: string;
  timeSlotUuid: string;
  roomUuid: string;
}): Promise<{ entry_uuid: string; revision: number }> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/schedule-versions/${input.scheduleVersionUuid}/entries/${input.entryUuid}`,
    mutationResponseSchema,
    {
      method: 'PUT',
      ...jsonRequest({
        expected_revision: input.expectedRevision,
        time_slot_uuid: input.timeSlotUuid,
        room_uuid: input.roomUuid,
      }),
    },
  );
  return { entry_uuid: response.data.entry_uuid, revision: response.data.revision };
}

export async function swapScheduleEntries(input: {
  schoolUuid: string;
  scheduleVersionUuid: string;
  expectedRevision: number;
  firstEntryUuid: string;
  secondEntryUuid: string;
}): Promise<{ revision: number; operation_uuid: string }> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/schedule-versions/${input.scheduleVersionUuid}/entries/${input.firstEntryUuid}/swap`,
    swapResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({
        expected_revision: input.expectedRevision,
        second_entry_uuid: input.secondEntryUuid,
      }),
    },
  );
  return { revision: response.data.revision, operation_uuid: response.data.operation_uuid };
}

export async function restoreScheduleEdit(input: {
  schoolUuid: string;
  scheduleVersionUuid: string;
  expectedRevision: number;
  direction: 'undo' | 'redo';
}): Promise<{ revision: number; operation_uuid: string }> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/schedule-versions/${input.scheduleVersionUuid}/edit-history/${input.direction}`,
    restoreResponseSchema,
    { method: 'POST', ...jsonRequest({ expected_revision: input.expectedRevision }) },
  );
  return { revision: response.data.revision, operation_uuid: response.data.operation_uuid };
}

export async function getScheduleEditHistory(
  schoolUuid: string,
  scheduleVersionUuid: string,
): Promise<BackendScheduleEditHistory> {
  const response = await requestApi(
    `/schools/${schoolUuid}/schedule-versions/${scheduleVersionUuid}/edit-history`,
    historyResponseSchema,
  );
  return response.data;
}

export async function listScheduleReviews(
  schoolUuid: string,
  scheduleVersionUuid: string,
): Promise<BackendScheduleReview[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/schedule-versions/${scheduleVersionUuid}/reviews`,
    reviewsResponseSchema,
  );
  return response.data;
}

export async function getScheduleEntryEditOptions(
  schoolUuid: string,
  scheduleVersionUuid: string,
  entryUuid: string,
) {
  const response = await requestApi(
    `/schools/${schoolUuid}/schedule-versions/${scheduleVersionUuid}/entries/${entryUuid}/edit-options`,
    editOptionsResponseSchema,
  );
  return response.data;
}

export async function transitionScheduleVersion(input: {
  schoolUuid: string;
  scheduleVersionUuid: string;
  expectedRevision: number;
  action: 'submit_review' | 'approve' | 'request_changes' | 'publish';
  comment: string;
}): Promise<BackendScheduleWorkflow> {
  const response = await requestApi(
    `/schools/${input.schoolUuid}/schedule-versions/${input.scheduleVersionUuid}/workflow`,
    workflowResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({
        expected_revision: input.expectedRevision,
        action: input.action,
        comment: input.comment,
      }),
    },
  );
  return response.data;
}
