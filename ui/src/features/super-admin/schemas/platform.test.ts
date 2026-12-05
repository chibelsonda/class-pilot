import { describe, expect, it } from 'vitest';
import { billingReviewSchema, curriculumReviewSchema, planManagementSchema } from './platform';

describe('platform administration schemas', () => {
  it('requires a future end date for approval', () => {
    expect(
      billingReviewSchema.safeParse({
        request_uuid: '10000000-0000-4000-8000-000000000001',
        decision: 'approved',
        period_ends_at: '2020-01-01',
        grace_days: 7,
        external_reference: '',
        review_notes: '',
      }).success,
    ).toBe(false);
  });

  it('accepts configurable plan pricing and limits', () => {
    expect(
      planManagementSchema.safeParse({
        plan_uuid: null,
        code: 'regional_enterprise',
        name: 'Regional Enterprise',
        description: '',
        currency: 'PHP',
        monthly_price: 1000,
        annual_price: 10000,
        trial_days: 30,
        is_active: true,
        max_teachers: 1000,
        max_sections: 500,
        max_users: 500,
        max_schedule_versions: 1000,
        imports: true,
        reports: true,
        advanced_solver: true,
      }).success,
    ).toBe(true);
  });

  it('names a missing billing request', () => {
    const result = billingReviewSchema.safeParse({
      request_uuid: '',
      decision: 'rejected',
      period_ends_at: '',
      grace_days: 7,
      external_reference: '',
      review_notes: '',
    });

    expect(result.error?.flatten().fieldErrors.request_uuid).toEqual(['Select a billing request']);
  });

  it('requires an auditable curriculum review explanation', () => {
    const result = curriculumReviewSchema.safeParse({
      version_uuid: '10000000-0000-4000-8000-000000000001',
      decision: 'approved',
      review_notes: 'Too short',
    });

    expect(result.error?.flatten().fieldErrors.review_notes).toEqual([
      'Explain the source review in at least 10 characters.',
    ]);
  });
});
