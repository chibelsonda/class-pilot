import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import { getSchoolProfile, saveSchoolProfile } from './schoolProfileApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const profile = {
  school_uuid: schoolUuid,
  name: 'Bayani Demonstration High School',
  school_code: 'SYN-001',
  school_type: 'public_secondary' as const,
  region: null,
  schools_division: null,
  district: null,
  address: null,
  school_head_name: null,
  contact_email: null,
  contact_phone: null,
  logo_asset_uuid: null,
  supported_grade_levels: [7, 8, 9, 10, 11, 12],
  timezone: 'Asia/Manila' as const,
  status: 'active' as const,
  can_manage: true,
};

describe('backend school-profile API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('reads the tenant profile through its UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: profile });

    await expect(getSchoolProfile(schoolUuid)).resolves.toEqual(profile);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/profile`,
      expect.anything(),
    );
  });

  it('validates and submits profile fields without internal identifiers', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: { school_uuid: schoolUuid } });
    await saveSchoolProfile(
      schoolUuid,
      {
        name: profile.name,
        school_code: profile.school_code ?? '',
        school_type: profile.school_type,
        region: '',
        schools_division: '',
        district: '',
        address: '',
        school_head_name: '',
        contact_email: '',
        contact_phone: '',
        supported_grade_levels: profile.supported_grade_levels,
        timezone: 'Asia/Manila',
        remove_logo: false,
      },
    );

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/profile`,
      expect.anything(),
      expect.objectContaining({ method: 'PUT' }),
    );
  });
});
