import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import { subscriptionChangeSchema, type SubscriptionChangeValues } from '../schemas/subscription';
import {
  backendBillingRequestSchema,
  backendSchoolSubscriptionSchema,
  backendSubscriptionPlanSchema,
  type BackendBillingRequest,
  type BackendSchoolSubscription,
  type BackendSubscriptionPlan,
} from '../schemas/backendSubscriptions';

const plansResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendSubscriptionPlanSchema),
});
const subscriptionResponseSchema = z.object({
  success: z.literal(true),
  data: backendSchoolSubscriptionSchema,
});
const requestsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendBillingRequestSchema),
});
const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({ request_uuid: z.string().uuid(), status: z.string() }),
});

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listSubscriptionPlans(): Promise<BackendSubscriptionPlan[]> {
  const response = await requestApi('/subscriptions/plans', plansResponseSchema);
  return response.data;
}

export async function getSchoolSubscription(
  schoolUuid: string,
): Promise<BackendSchoolSubscription> {
  const response = await requestApi(
    `/schools/${schoolUuid}/subscription`,
    subscriptionResponseSchema,
  );
  return response.data;
}

export async function listBillingRequests(schoolUuid: string): Promise<BackendBillingRequest[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/billing-requests`,
    requestsResponseSchema,
  );
  return response.data;
}

export async function requestSubscriptionChange(
  schoolUuid: string,
  rawValues: SubscriptionChangeValues,
): Promise<{ request_uuid: string; status: 'pending' }> {
  const values = subscriptionChangeSchema.parse(rawValues);
  const response = await requestApi(
    `/schools/${schoolUuid}/billing-requests`,
    mutationResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({
        plan_uuid: values.plan_uuid,
        billing_interval: values.billing_interval,
        notes: values.notes,
      }),
    },
  );
  if (response.data.status !== 'pending')
    throw new Error('The backend returned an unexpected billing request.');
  return { request_uuid: response.data.request_uuid, status: 'pending' };
}

export async function cancelBillingRequest(schoolUuid: string, requestUuid: string): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/billing-requests/${requestUuid}`,
    mutationResponseSchema,
    { method: 'DELETE' },
  );
}
