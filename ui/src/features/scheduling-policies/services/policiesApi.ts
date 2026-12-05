import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import type { SchedulingPolicyValues } from '../schemas/policy';
import {
  backendSchedulingPolicySchema,
  type BackendSchedulingPolicy,
} from '../schemas/backendPolicy';

const listResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendSchedulingPolicySchema),
});
const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({ uuid: z.string().uuid() }),
});
const emptyResponseSchema = z.object({ success: z.literal(true) });

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

function policyBody(values: SchedulingPolicyValues): Record<string, string | number> {
  return {
    name: values.name,
    optimization_preset: values.optimization_preset,
    max_consecutive_periods: values.max_consecutive_periods,
    minimize_teacher_gaps_weight: values.minimize_teacher_gaps_weight,
    minimize_section_gaps_weight: values.minimize_section_gaps_weight,
    distribute_subjects_weight: values.distribute_subjects_weight,
    minimize_room_transfers_weight: values.minimize_room_transfers_weight,
    preferred_periods_weight: values.preferred_periods_weight,
    reduce_consecutive_weight: values.reduce_consecutive_weight,
    designated_rooms_weight: values.designated_rooms_weight,
    balance_early_late_weight: values.balance_early_late_weight,
    preserve_existing_weight: values.preserve_existing_weight,
  };
}

export async function listSchedulingPolicies(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<BackendSchedulingPolicy[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/scheduling-policies`,
    listResponseSchema,
  );
  return response.data;
}

export async function saveSchedulingPolicy(input: {
  schoolUuid: string;
  policyUuid: string | null;
  values: SchedulingPolicyValues;
}): Promise<string> {
  const method = input.policyUuid ? 'PUT' : 'POST';
  const path = `/schools/${input.schoolUuid}/scheduling-policies${input.policyUuid ? `/${input.policyUuid}` : ''}`;
  const response = await requestApi(path, mutationResponseSchema, {
    ...jsonRequest(policyBody(input.values)),
    method,
  });
  return response.data.uuid;
}

export async function assignSchedulingPolicy(
  schoolUuid: string,
  academicTermUuid: string,
  policyUuid: string,
): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/scheduling-policies/${policyUuid}`,
    emptyResponseSchema,
    { method: 'PUT' },
  );
}

export async function archiveSchedulingPolicy(
  schoolUuid: string,
  policyUuid: string,
): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/scheduling-policies/${policyUuid}`,
    emptyResponseSchema,
    { method: 'DELETE' },
  );
}
