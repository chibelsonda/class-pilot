import { z } from 'zod';
import { requiredUuidSchema } from '@/shared/schemas/identifiers';

export const billingIntervalSchema = z.enum(['monthly', 'annual']);

export const subscriptionChangeSchema = z.object({
  plan_uuid: requiredUuidSchema('Select a subscription plan'),
  billing_interval: billingIntervalSchema,
  notes: z.string().trim().max(1000, 'Notes must be 1,000 characters or fewer.').default(''),
});

export type SubscriptionChangeValues = z.infer<typeof subscriptionChangeSchema>;
