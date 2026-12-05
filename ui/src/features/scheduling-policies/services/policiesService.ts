import type { UUID } from '@/shared/schemas/identifiers';
import type { SchedulingPolicyProfileApiRow } from '@/shared/types/database';
import { schedulingPolicySchema, type SchedulingPolicyValues } from '../schemas/policy';
import * as policiesApi from './policiesApi';

export async function listSchedulingPolicies(
  schoolUuid: UUID,
  academicTermUuid: UUID,
): Promise<SchedulingPolicyProfileApiRow[]> {
  return policiesApi.listSchedulingPolicies(schoolUuid, academicTermUuid);
}

export async function saveSchedulingPolicy(
  schoolUuid: UUID,
  policyUuid: UUID | null,
  rawValues: SchedulingPolicyValues,
): Promise<void> {
  const values = schedulingPolicySchema.parse(rawValues);
  await policiesApi.saveSchedulingPolicy({ schoolUuid, policyUuid, values });
}

export async function assignSchedulingPolicy(
  schoolUuid: UUID,
  academicTermUuid: UUID,
  policyUuid: UUID,
): Promise<void> {
  await policiesApi.assignSchedulingPolicy(schoolUuid, academicTermUuid, policyUuid);
}

export async function archiveSchedulingPolicy(schoolUuid: UUID, policyUuid: UUID): Promise<void> {
  await policiesApi.archiveSchedulingPolicy(schoolUuid, policyUuid);
}
