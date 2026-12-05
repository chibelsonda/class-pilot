import type {
  ScheduleEntryEditOptionsApiRow,
  ScheduleEditHistoryApiRow,
  ScheduleReviewApiRow,
  ScheduleWorkflowResultApiRow,
} from '@/shared/types/database';
import {
  reviewDecisionSchema,
  scheduleEntryEditSchema,
  scheduleEntrySwapSchema,
  type ReviewDecisionValues,
  type ScheduleEntryEditValues,
  type ScheduleEntrySwapValues,
} from '../schemas/workflow';
import * as workflowApi from './workflowApi';

export async function updateScheduleEntry(
  schoolUuid: string,
  scheduleVersionUuid: string,
  expectedRevision: number,
  entryUuid: string,
  rawValues: ScheduleEntryEditValues,
): Promise<{ entry_uuid: string; revision: number }> {
  const values = scheduleEntryEditSchema.parse(rawValues);
  return workflowApi.updateScheduleEntry({
    schoolUuid,
    scheduleVersionUuid,
    expectedRevision,
    entryUuid,
    timeSlotUuid: values.time_slot_uuid,
    roomUuid: values.room_uuid,
  });
}

export async function swapScheduleEntries(
  schoolUuid: string,
  scheduleVersionUuid: string,
  expectedRevision: number,
  firstEntryUuid: string,
  rawValues: ScheduleEntrySwapValues,
): Promise<{ revision: number; operation_uuid: string }> {
  const values = scheduleEntrySwapSchema.parse(rawValues);
  return workflowApi.swapScheduleEntries({
    schoolUuid,
    scheduleVersionUuid,
    expectedRevision,
    firstEntryUuid,
    secondEntryUuid: values.second_entry_uuid,
  });
}

export async function restoreScheduleEdit(
  schoolUuid: string,
  scheduleVersionUuid: string,
  expectedRevision: number,
  direction: 'undo' | 'redo',
): Promise<{ revision: number; operation_uuid: string }> {
  return workflowApi.restoreScheduleEdit({
    schoolUuid,
    scheduleVersionUuid,
    expectedRevision,
    direction,
  });
}

export async function getScheduleEditHistory(
  schoolUuid: string,
  scheduleVersionUuid: string,
): Promise<ScheduleEditHistoryApiRow> {
  return workflowApi.getScheduleEditHistory(schoolUuid, scheduleVersionUuid);
}

export function subscribeToScheduleChanges(
  scheduleVersionUuid: string,
  onChange: () => void,
  onError?: (message: string) => void,
): () => void {
  void scheduleVersionUuid;
  void onChange;
  onError?.('Live timetable refresh is not available in the local backend yet.');
  return () => undefined;
}

export async function transitionScheduleVersion(
  schoolUuid: string,
  scheduleVersionUuid: string,
  expectedRevision: number,
  action: 'submit_review' | 'approve' | 'request_changes' | 'publish',
  comment = '',
): Promise<ScheduleWorkflowResultApiRow> {
  if (action === 'approve' || action === 'request_changes') {
    reviewDecisionSchema.parse({ action, comment });
  }
  return workflowApi.transitionScheduleVersion({
    schoolUuid,
    scheduleVersionUuid,
    expectedRevision,
    action,
    comment,
  });
}

export async function submitReviewDecision(
  schoolUuid: string,
  scheduleVersionUuid: string,
  expectedRevision: number,
  rawValues: ReviewDecisionValues,
): Promise<ScheduleWorkflowResultApiRow> {
  const values = reviewDecisionSchema.parse(rawValues);
  return workflowApi.transitionScheduleVersion(
    schoolUuid,
    scheduleVersionUuid,
    expectedRevision,
    values.action,
    values.comment,
  );
}

export async function listScheduleReviews(
  schoolUuid: string,
  scheduleVersionUuid: string,
): Promise<ScheduleReviewApiRow[]> {
  return workflowApi.listScheduleReviews(schoolUuid, scheduleVersionUuid);
}

export async function getScheduleEntryEditOptions(
  schoolUuid: string,
  scheduleVersionUuid: string,
  entryUuid: string,
): Promise<ScheduleEntryEditOptionsApiRow> {
  return workflowApi.getScheduleEntryEditOptions(schoolUuid, scheduleVersionUuid, entryUuid);
}
