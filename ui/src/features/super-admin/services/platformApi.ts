import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendPlatformAuditSchema,
  backendPlatformBillingSchema,
  backendPlatformContextSchema,
  backendPlatformCurriculumReviewSchema,
  backendPlatformMutationResponseSchema,
  backendPlatformOverviewSchema,
  backendPlatformPlanSchema,
  backendPlatformSchoolSchema,
} from '../schemas/backendPlatform';
import {
  billingReviewSchema,
  curriculumReviewSchema,
  planManagementSchema,
  schoolStatusChangeSchema,
  type BillingReviewValues,
  type CurriculumReviewValues,
  type PlanManagementValues,
  type SchoolStatusChangeValues,
} from '../schemas/platform';

const contextResponseSchema = z.object({
  success: z.literal(true),
  data: backendPlatformContextSchema.nullable(),
});
const overviewResponseSchema = z.object({
  success: z.literal(true),
  data: backendPlatformOverviewSchema,
});
const schoolsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendPlatformSchoolSchema),
});
const plansResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendPlatformPlanSchema),
});
const billingResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendPlatformBillingSchema),
});
const auditResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendPlatformAuditSchema),
});
const curriculumResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendPlatformCurriculumReviewSchema),
});

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function hasPlatformAccess(): Promise<boolean> {
  const response = await requestApi('/platform/context', contextResponseSchema);
  return response.data !== null && response.data.is_platform_administrator;
}

export async function getPlatformOverview() {
  const response = await requestApi('/platform/overview', overviewResponseSchema);
  return response.data;
}

export async function listPlatformSchools(search = '') {
  const query = new URLSearchParams({ search, page: '1', page_size: '100' });
  const response = await requestApi(`/platform/schools?${query}`, schoolsResponseSchema);
  return response.data;
}

export async function updatePlatformSchoolStatus(
  rawValues: SchoolStatusChangeValues,
): Promise<void> {
  const values = schoolStatusChangeSchema.parse(rawValues);
  await requestApi(
    `/platform/schools/${values.school_uuid}/status`,
    backendPlatformMutationResponseSchema,
    { method: 'PATCH', ...jsonRequest({ status: values.status }) },
  );
}

export async function listPlatformSubscriptionPlans() {
  const response = await requestApi('/platform/subscription-plans', plansResponseSchema);
  return response.data;
}

export async function saveSubscriptionPlan(rawValues: PlanManagementValues): Promise<void> {
  const values = planManagementSchema.parse(rawValues);
  const response = await requestApi(
    '/platform/subscription-plans',
    z.object({ success: z.literal(true), data: z.object({ plan_uuid: z.string().uuid() }) }),
    {
      method: 'PUT',
      ...jsonRequest({
        plan_uuid: values.plan_uuid,
        code: values.code,
        name: values.name,
        description: values.description,
        currency: values.currency,
        monthly_price_minor: Math.round(values.monthly_price * 100),
        annual_price_minor: Math.round(values.annual_price * 100),
        trial_days: values.trial_days,
        is_active: values.is_active,
        entitlements: {
          max_teachers: { enabled: true, limit: values.max_teachers },
          max_sections: { enabled: true, limit: values.max_sections },
          max_users: { enabled: true, limit: values.max_users },
          max_schedule_versions: { enabled: true, limit: values.max_schedule_versions },
          imports: { enabled: values.imports, limit: null },
          reports: { enabled: values.reports, limit: null },
          advanced_solver: { enabled: values.advanced_solver, limit: null },
        },
      }),
    },
  );
  if (!response.data.plan_uuid)
    throw new Error('The backend did not confirm the subscription plan.');
}

export async function listPlatformBillingRequests() {
  const response = await requestApi(
    '/platform/billing-requests?status=pending&limit=200',
    billingResponseSchema,
  );
  return response.data;
}

export async function reviewBillingRequest(rawValues: BillingReviewValues): Promise<void> {
  const values = billingReviewSchema.parse(rawValues);
  await requestApi(
    `/platform/billing-requests/${values.request_uuid}/review`,
    backendPlatformMutationResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({
        decision: values.decision,
        period_ends_at:
          values.decision === 'approved' ? new Date(values.period_ends_at).toISOString() : null,
        grace_days: values.grace_days,
        external_reference: values.external_reference,
        review_notes: values.review_notes,
      }),
    },
  );
}

export async function listPlatformAuditLogs() {
  const response = await requestApi(
    '/platform/audit-logs?action=&page=1&page_size=100',
    auditResponseSchema,
  );
  return response.data;
}

export async function listPlatformCurriculumReviews() {
  const response = await requestApi(
    '/platform/curriculum-reviews?status=pending_review&limit=200',
    curriculumResponseSchema,
  );
  return response.data;
}

export async function reviewPlatformCurriculumVersion(
  rawValues: CurriculumReviewValues,
): Promise<void> {
  const values = curriculumReviewSchema.parse(rawValues);
  await requestApi(
    `/platform/curriculum-reviews/${values.version_uuid}/review`,
    backendPlatformMutationResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({ decision: values.decision, review_notes: values.review_notes }),
    },
  );
}
