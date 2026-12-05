import { describe, expect, it } from 'vitest';
import { backendSchoolProfileSchema } from './backendSchoolProfile';
import { schoolLogoSchema, schoolProfileSchema } from './schoolProfile';

const validProfile = {
  name: 'Rizal National High School',
  school_code: '301234',
  school_type: 'public_secondary',
  region: 'NCR',
  schools_division: 'Quezon City',
  district: 'District 1',
  address: 'Quezon City',
  school_head_name: 'Juan Dela Cruz',
  contact_email: 'school@example.edu.ph',
  contact_phone: '+63 2 1234 5678',
  supported_grade_levels: [7, 8, 9, 10, 11, 12],
  timezone: 'Asia/Manila',
  remove_logo: false,
} as const;

describe('school profile schema', () => {
  it('accepts a complete school profile', () => {
    expect(schoolProfileSchema.safeParse(validProfile).success).toBe(true);
  });

  it('requires at least one supported grade level', () => {
    expect(
      schoolProfileSchema.safeParse({ ...validProfile, supported_grade_levels: [] }).success,
    ).toBe(false);
  });

  it('normalizes omitted nullable fields from the backend to null', () => {
    const parsed = backendSchoolProfileSchema.parse({
      school_uuid: '10000000-0000-4000-8000-000000000001',
      name: 'Rizal National High School',
      school_type: 'public_secondary',
      supported_grade_levels: [7, 8, 9, 10, 11, 12],
      timezone: 'Asia/Manila',
      status: 'active',
      can_manage: true,
    });

    expect(parsed).toMatchObject({
      school_code: null,
      region: null,
      schools_division: null,
      district: null,
      address: null,
      school_head_name: null,
      contact_email: null,
      contact_phone: null,
      logo_asset_uuid: null,
    });
  });

  it('rejects oversized logo files', () => {
    const file = new File([new Uint8Array(2 * 1024 * 1024 + 1)], 'logo.png', {
      type: 'image/png',
    });
    expect(schoolLogoSchema.safeParse(file).success).toBe(false);
  });
});
