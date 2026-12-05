import { describe, expect, it } from 'vitest';
import { subscriptionChangeSchema } from './subscription';

describe('subscriptionChangeSchema', () => {
  it('accepts a UUID-addressed manual billing request', () => {
    expect(
      subscriptionChangeSchema.parse({
        plan_uuid: '10000000-0000-4000-8000-000000000001',
        billing_interval: 'annual',
        notes: 'Please send the invoice to the school accounting office.',
      }),
    ).toMatchObject({ billing_interval: 'annual' });
  });

  it('rejects invalid identifiers and unsupported intervals', () => {
    const result = subscriptionChangeSchema.safeParse({
      plan_uuid: '1',
      billing_interval: 'weekly',
      notes: '',
    });

    expect(result.success).toBe(false);
    expect(result.error?.flatten().fieldErrors.plan_uuid).toEqual(['Select a subscription plan']);
  });
});
