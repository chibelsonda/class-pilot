import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  inviteMember,
  listInvitations,
  listMembers,
  revokeInvitation,
  updateMember,
} from './membersApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const membershipUuid = '20000000-0000-4000-8000-000000000001';
const invitationUuid = 'b0000000-0000-4000-8000-000000000001';

describe('backend members API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('loads tenant members and invitations through UUID routes', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });
    await expect(listMembers(schoolUuid)).resolves.toEqual([]);
    await expect(listInvitations(schoolUuid)).resolves.toEqual([]);
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/members`,
      expect.anything(),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/invitations`,
      expect.anything(),
    );
  });

  it('updates members and creates or revokes invitations using public UUIDs', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        membership_uuid: membershipUuid,
        display_name: 'Teacher Example',
        email: 'teacher@example.test',
        status: 'active',
        role_codes: ['teacher'],
        is_current_user: false,
        joined_at: '2026-12-03T00:00:00Z',
        updated_at: '2026-12-03T00:00:00Z',
      },
    });
    await updateMember(schoolUuid, membershipUuid, {
      role_codes: ['teacher'],
      status: 'active',
    });
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/members/${membershipUuid}`,
      expect.anything(),
      expect.objectContaining({ method: 'PUT' }),
    );

    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        invitation_uuid: invitationUuid,
        email: 'invite@example.test',
        role_code: 'viewer',
        expires_at: '2026-12-10T00:00:00Z',
        claim_code: 'a'.repeat(48),
        delivery_status: 'pending',
        delivery_error_code: null,
      },
    });
    await inviteMember({
      school_uuid: schoolUuid,
      email: 'invite@example.test',
      role_code: 'viewer',
    });
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/invitations`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );

    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { invitation_uuid: invitationUuid, status: 'revoked' },
    });
    await revokeInvitation(schoolUuid, invitationUuid);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/invitations/${invitationUuid}`,
      expect.anything(),
      { method: 'DELETE' },
    );
  });
});
