import { beforeEach, describe, expect, it, vi } from 'vitest';

const invite = vi.hoisted(() => vi.fn());
vi.mock('./membersApi', () => ({ inviteMember: invite }));

import { inviteMember } from './membersService';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const invitation = {
  invitation_uuid: '10000000-0000-4000-8000-000000000002',
  email: 'teacher@example.test',
  role_code: 'teacher',
  expires_at: '2026-12-08T00:00:00.000Z',
  claim_code: 'a'.repeat(48),
  delivery_status: 'pending' as const,
  delivery_error_code: null,
};

describe('inviteMember', () => {
  beforeEach(() => invite.mockReset().mockResolvedValue(invitation));

  it('uses the local backend invitation contract', async () => {
    const input = { school_uuid: schoolUuid, email: invitation.email, role_code: 'teacher' };
    await expect(inviteMember(input)).resolves.toEqual(invitation);
    expect(invite).toHaveBeenCalledWith(input);
  });
});
