import { describe, expect, it } from 'vitest';
import { claimInvitationSchema, onboardingSchema } from '../schemas/onboarding';

const validOnboarding = {
  name: 'Bayani High School',
  school_code: 'BHS-001',
  school_year_name: 'SY 2026–2027',
  school_year_starts_on: '2026-06-08',
  school_year_ends_on: '2027-04-08',
  term_name: 'Term 1',
  term_ends_on: '2026-09-25',
};

describe('school onboarding schema', () => {
  it('accepts a term contained by the school year', () => {
    expect(onboardingSchema.safeParse(validOnboarding).success).toBe(true);
  });

  it('rejects a school year with reversed dates', () => {
    const result = onboardingSchema.safeParse({
      ...validOnboarding,
      school_year_ends_on: '2026-05-31',
    });
    expect(result.success).toBe(false);
  });

  it('rejects a term ending outside the school year', () => {
    const result = onboardingSchema.safeParse({ ...validOnboarding, term_ends_on: '2027-04-09' });
    expect(result.success).toBe(false);
  });

  it('rejects a first term that consumes the whole school year', () => {
    const result = onboardingSchema.safeParse({ ...validOnboarding, term_ends_on: '2027-04-08' });
    expect(result.success).toBe(false);
  });
});

describe('invitation claim schema', () => {
  it('accepts a 48-character hexadecimal claim code', () => {
    expect(claimInvitationSchema.safeParse({ claim_code: 'a'.repeat(48) }).success).toBe(true);
  });

  it('rejects malformed claim codes', () => {
    expect(claimInvitationSchema.safeParse({ claim_code: 'not-a-token' }).success).toBe(false);
  });
});
