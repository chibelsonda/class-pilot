import { z } from 'zod';
import { requiredUuidSchema } from '@/shared/schemas/identifiers';

export const schoolStatusChangeSchema = z.object({
  school_uuid: requiredUuidSchema('Select a school'),
  status: z.enum(['active', 'suspended']),
});

export const billingReviewSchema = z
  .object({
    request_uuid: requiredUuidSchema('Select a billing request'),
    decision: z.enum(['approved', 'rejected']),
    period_ends_at: z.string().default(''),
    grace_days: z.coerce.number().int().min(0).max(30).default(7),
    external_reference: z.string().trim().max(200).default(''),
    review_notes: z.string().trim().max(1000).default(''),
  })
  .superRefine((value, context) => {
    if (value.decision !== 'approved') return;
    const timestamp = Date.parse(value.period_ends_at);
    if (!Number.isFinite(timestamp) || timestamp <= Date.now()) {
      context.addIssue({
        code: 'custom',
        path: ['period_ends_at'],
        message: 'Choose a future subscription end date.',
      });
    }
  });

export const planManagementSchema = z.object({
  plan_uuid: requiredUuidSchema('Select a subscription plan').nullable(),
  code: z
    .string()
    .trim()
    .regex(/^[a-z][a-z0-9_]*$/, 'Use lowercase letters, numbers, or underscores.'),
  name: z.string().trim().min(2).max(80),
  description: z.string().trim().max(500).default(''),
  currency: z
    .string()
    .trim()
    .toUpperCase()
    .regex(/^[A-Z]{3}$/, 'Use a 3-letter currency code.'),
  monthly_price: z.coerce.number().min(0).max(100_000_000),
  annual_price: z.coerce.number().min(0).max(100_000_000),
  trial_days: z.coerce.number().int().min(0).max(90),
  is_active: z.boolean(),
  max_teachers: z.coerce.number().int().min(1).max(100_000),
  max_sections: z.coerce.number().int().min(1).max(100_000),
  max_users: z.coerce.number().int().min(1).max(100_000),
  max_schedule_versions: z.coerce.number().int().min(1).max(1_000_000),
  imports: z.boolean(),
  reports: z.boolean(),
  advanced_solver: z.boolean(),
});

export const curriculumReviewSchema = z.object({
  version_uuid: requiredUuidSchema('Select a curriculum version'),
  decision: z.enum(['approved', 'rejected']),
  review_notes: z
    .string()
    .trim()
    .min(10, 'Explain the source review in at least 10 characters.')
    .max(1000),
});

export type BillingReviewValues = z.infer<typeof billingReviewSchema>;
export type CurriculumReviewValues = z.infer<typeof curriculumReviewSchema>;
export type PlanManagementValues = z.infer<typeof planManagementSchema>;
export type SchoolStatusChangeValues = z.infer<typeof schoolStatusChangeSchema>;
