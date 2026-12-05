import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import { claimSchoolInvitation, onboardSchool } from './schoolsApi';

const school = {
  school_uuid: '10000000-0000-4000-8000-000000000001',
  membership_uuid: '20000000-0000-4000-8000-000000000001',
  name: 'Bayani Demonstration High School',
  school_code: 'SYN-001',
  timezone: 'Asia/Manila',
  role_codes: ['teacher'],
  school_year_uuid: null,
  school_year_name: null,
  academic_term_uuid: null,
  academic_term_name: null,
};

describe('backend schools API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('claims invitations through the authenticated backend contract', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: school });

    await expect(claimSchoolInvitation(` ${'a'.repeat(48)} `)).resolves.toEqual(school);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/invitations/claim',
      expect.anything(),
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({ claim_code: 'a'.repeat(48) }),
      }),
    );
  });

  it('onboards a school through the authenticated backend contract', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: school });

    await expect(
      onboardSchool({
        name: school.name,
        schoolCode: school.school_code ?? '',
        schoolYearName: 'SY 2026-2027',
        schoolYearStartsOn: '2026-06-01',
        schoolYearEndsOn: '2027-04-30',
        termName: 'First Term',
        termEndsOn: '2026-08-31',
      }),
    ).resolves.toEqual(school);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/onboard',
      expect.anything(),
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({
          name: school.name,
          school_code: school.school_code,
          school_year_name: 'SY 2026-2027',
          school_year_starts_on: '2026-06-01',
          school_year_ends_on: '2027-04-30',
          term_name: 'First Term',
          term_ends_on: '2026-08-31',
          timezone: 'Asia/Manila',
        }),
      }),
    );
  });
});
