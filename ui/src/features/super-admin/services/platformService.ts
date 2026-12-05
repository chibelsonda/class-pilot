import { uuidSchema, type UUID } from '@/shared/schemas/identifiers';
import type { infer as ZodInfer } from 'zod';
import type {
  backendPlatformAuditSchema,
  backendPlatformBillingSchema,
  backendPlatformCurriculumReviewSchema,
  backendPlatformOverviewSchema,
  backendPlatformPlanSchema,
  backendPlatformSchoolSchema,
} from '../schemas/backendPlatform';
import type {
  BillingReviewValues,
  CurriculumReviewValues,
  PlanManagementValues,
  SchoolStatusChangeValues,
} from '../schemas/platform';
import * as platformApi from './platformApi';

export type PlatformOverviewDto = ZodInfer<typeof backendPlatformOverviewSchema>;
export type PlatformSchoolDto = ZodInfer<typeof backendPlatformSchoolSchema>;
export type PlatformBillingDto = ZodInfer<typeof backendPlatformBillingSchema>;
export type PlatformAuditDto = ZodInfer<typeof backendPlatformAuditSchema>;
export type PlatformPlanDto = ZodInfer<typeof backendPlatformPlanSchema>;
export type PlatformCurriculumReviewDto = ZodInfer<typeof backendPlatformCurriculumReviewSchema>;

export function hasPlatformAccess(): Promise<boolean> {
  return platformApi.hasPlatformAccess();
}

export function getPlatformOverview(): Promise<PlatformOverviewDto> {
  return platformApi.getPlatformOverview();
}

export function listPlatformSchools(search = ''): Promise<PlatformSchoolDto[]> {
  return platformApi.listPlatformSchools(search);
}

export function updatePlatformSchoolStatus(values: SchoolStatusChangeValues): Promise<void> {
  return platformApi.updatePlatformSchoolStatus(values);
}

export function listPlatformBillingRequests(): Promise<PlatformBillingDto[]> {
  return platformApi.listPlatformBillingRequests();
}

export function reviewBillingRequest(values: BillingReviewValues): Promise<void> {
  return platformApi.reviewBillingRequest(values);
}

export function saveSubscriptionPlan(values: PlanManagementValues): Promise<void> {
  return platformApi.saveSubscriptionPlan(values);
}

export function listPlatformSubscriptionPlans(): Promise<PlatformPlanDto[]> {
  return platformApi.listPlatformSubscriptionPlans();
}

export function listPlatformAuditLogs(): Promise<PlatformAuditDto[]> {
  return platformApi.listPlatformAuditLogs();
}

export function listPlatformCurriculumReviews(): Promise<PlatformCurriculumReviewDto[]> {
  return platformApi.listPlatformCurriculumReviews();
}

export function reviewPlatformCurriculumVersion(values: CurriculumReviewValues): Promise<void> {
  return platformApi.reviewPlatformCurriculumVersion(values);
}

export function asUuid(value: string): UUID {
  return uuidSchema.parse(value);
}
