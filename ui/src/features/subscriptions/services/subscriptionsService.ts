import type { UUID } from '@/shared/schemas/identifiers';
import { subscriptionChangeSchema, type SubscriptionChangeValues } from '../schemas/subscription';
import * as subscriptionsApi from './subscriptionsApi';

export type SubscriptionPlanDto = Awaited<
  ReturnType<typeof subscriptionsApi.listSubscriptionPlans>
>[number];
export type SchoolSubscriptionDto = Awaited<
  ReturnType<typeof subscriptionsApi.getSchoolSubscription>
>;
export type BillingRequestDto = Awaited<
  ReturnType<typeof subscriptionsApi.listBillingRequests>
>[number];

export async function listSubscriptionPlans(): Promise<SubscriptionPlanDto[]> {
  return subscriptionsApi.listSubscriptionPlans();
}

export async function getSchoolSubscription(schoolUuid: UUID): Promise<SchoolSubscriptionDto> {
  return subscriptionsApi.getSchoolSubscription(schoolUuid);
}

export async function listBillingRequests(schoolUuid: UUID): Promise<BillingRequestDto[]> {
  return subscriptionsApi.listBillingRequests(schoolUuid);
}

export async function requestSubscriptionChange(
  schoolUuid: UUID,
  rawValues: SubscriptionChangeValues,
): Promise<{ request_uuid: UUID; status: 'pending' }> {
  const values = subscriptionChangeSchema.parse(rawValues);
  return subscriptionsApi.requestSubscriptionChange(schoolUuid, values);
}

export async function cancelBillingRequest(schoolUuid: UUID, requestUuid: UUID): Promise<void> {
  await subscriptionsApi.cancelBillingRequest(schoolUuid, requestUuid);
}
