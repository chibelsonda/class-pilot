import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

const entitlementSchema = z.object({
  enabled: z.boolean(),
  limit: z.number().int().nonnegative().nullable(),
});
const entitlementsSchema = z.record(z.string(), entitlementSchema);

export const backendSubscriptionPlanSchema = z.object({
  plan_uuid: uuidSchema,
  code: z.string().min(1),
  name: z.string().min(1),
  description: z.string().nullable(),
  currency: z.string().length(3),
  monthly_price_minor: z.number().int().nonnegative().nullable(),
  annual_price_minor: z.number().int().nonnegative().nullable(),
  trial_days: z.number().int().nonnegative(),
  entitlements: entitlementsSchema,
});

export const backendSchoolSubscriptionSchema = z.object({
  school_uuid: uuidSchema,
  subscription_uuid: uuidSchema,
  plan_uuid: uuidSchema,
  plan_code: z.string().min(1),
  plan_name: z.string().min(1),
  status: z.enum(['trialing', 'active', 'grace_period', 'expired', 'canceled']),
  billing_interval: z.enum(['monthly', 'annual']),
  starts_at: z.string(),
  trial_ends_at: z.string().nullable(),
  current_period_ends_at: z.string().nullable(),
  grace_ends_at: z.string().nullable(),
  currency: z.string().length(3),
  price_minor: z.number().int().nonnegative().nullable(),
  is_writable: z.boolean(),
  entitlements: entitlementsSchema,
  usage: z.object({
    teachers: z.number().int().nonnegative(),
    sections: z.number().int().nonnegative(),
    users: z.number().int().nonnegative(),
    schedule_versions: z.number().int().nonnegative(),
  }),
});

export const backendBillingRequestSchema = z.object({
  request_uuid: uuidSchema,
  plan_uuid: uuidSchema,
  plan_name: z.string().min(1),
  requested_interval: z.enum(['monthly', 'annual']),
  status: z.enum(['pending', 'approved', 'rejected', 'canceled']),
  notes: z.string().nullable(),
  review_notes: z.string().nullable(),
  created_at: z.string(),
  reviewed_at: z.string().nullable(),
});

export type BackendSubscriptionPlan = z.infer<typeof backendSubscriptionPlanSchema>;
export type BackendSchoolSubscription = z.infer<typeof backendSchoolSubscriptionSchema>;
export type BackendBillingRequest = z.infer<typeof backendBillingRequestSchema>;
