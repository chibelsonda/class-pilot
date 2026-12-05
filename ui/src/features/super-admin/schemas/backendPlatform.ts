import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendPlatformContextSchema = z.object({
  administrator_uuid: uuidSchema,
  is_platform_administrator: z.literal(true),
});

export const backendPlatformOverviewSchema = z.object({
  active_school_count: z.number().int().nonnegative(),
  suspended_school_count: z.number().int().nonnegative(),
  trialing_subscription_count: z.number().int().nonnegative(),
  active_subscription_count: z.number().int().nonnegative(),
  read_only_subscription_count: z.number().int().nonnegative(),
  pending_billing_request_count: z.number().int().nonnegative(),
});

export const backendPlatformSchoolSchema = z.object({
  school_uuid: uuidSchema,
  name: z.string().min(1),
  school_code: z.string().nullable(),
  status: z.enum(['active', 'inactive', 'suspended', 'archived']),
  plan_name: z.string().nullable(),
  subscription_status: z.string().nullable(),
  access_ends_at: z.string().nullable(),
  member_count: z.number().int().nonnegative(),
  teacher_count: z.number().int().nonnegative(),
  section_count: z.number().int().nonnegative(),
  total_count: z.number().int().nonnegative(),
});

export const backendPlatformBillingSchema = z.object({
  request_uuid: uuidSchema,
  school_uuid: uuidSchema,
  school_name: z.string().min(1),
  plan_uuid: uuidSchema,
  plan_name: z.string().min(1),
  requested_interval: z.enum(['monthly', 'annual']),
  status: z.enum(['pending', 'approved', 'rejected', 'canceled']),
  notes: z.string().nullable(),
  created_at: z.string(),
});

export const backendPlatformPlanSchema = z.object({
  plan_uuid: uuidSchema,
  code: z.string().min(1),
  name: z.string().min(1),
  description: z.string().nullable(),
  currency: z.string().length(3),
  monthly_price_minor: z.number().int().nonnegative().nullable(),
  annual_price_minor: z.number().int().nonnegative().nullable(),
  trial_days: z.number().int().nonnegative(),
  is_active: z.boolean(),
  entitlements: z.record(
    z.string(),
    z.object({ enabled: z.boolean(), limit: z.number().int().nonnegative().nullable() }),
  ),
});

export const backendPlatformAuditSchema = z.object({
  audit_uuid: uuidSchema,
  action: z.string().min(1),
  resource_type: z.string().min(1),
  resource_uuid: uuidSchema.nullable(),
  school_uuid: uuidSchema.nullable(),
  school_name: z.string().nullable(),
  change_summary: z.record(z.string(), z.unknown()),
  correlation_uuid: uuidSchema,
  created_at: z.string(),
  total_count: z.number().int().nonnegative(),
});

export const backendPlatformCurriculumReviewSchema = z.object({
  school_uuid: uuidSchema,
  school_name: z.string().min(1),
  curriculum_uuid: uuidSchema,
  curriculum_name: z.string().min(1),
  version_uuid: uuidSchema,
  version_label: z.string().min(1),
  effective_from: z.string().nullable(),
  effective_to: z.string().nullable(),
  verification_status: z.enum(['sample', 'unverified', 'pending_review', 'verified']),
  policy_reference: z.string().nullable(),
  requirement_count: z.number().int().nonnegative(),
  review_decision: z.enum(['approved', 'rejected']).nullable(),
  review_notes: z.string().nullable(),
  reviewed_at: z.string().nullable(),
  submitted_at: z.string(),
});

export const backendPlatformMutationResponseSchema = z.object({
  success: z.literal(true),
  data: z.record(z.string(), z.unknown()),
});
