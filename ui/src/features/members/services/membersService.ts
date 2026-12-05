import type { infer as ZodInfer } from 'zod';
import type { UUID } from '@/shared/schemas/identifiers';
import type { MemberLifecycleValues } from '../schemas/member';
import type { schoolRoleCodeSchema } from '../schemas/member';
import * as membersApi from './membersApi';

export interface InvitationDto {
  invitation_uuid: UUID;
  email: string;
  role_code: string;
  status: string;
  expires_at: string;
  created_at: string;
  delivery_status: 'not_requested' | 'pending' | 'sent' | 'failed';
  delivery_attempts: number;
  last_delivery_at: string | null;
  delivered_at: string | null;
  last_delivery_error: string | null;
}

export interface CreatedInvitationDto {
  invitation_uuid: UUID;
  email: string;
  role_code: string;
  expires_at: string;
  claim_code: string;
  delivery_status: 'pending' | 'sent' | 'failed';
  delivery_error_code: string | null;
}

export interface SchoolMemberDto {
  membership_uuid: UUID;
  display_name: string;
  email: string;
  status: 'active' | 'suspended';
  role_codes: Array<ZodInfer<typeof schoolRoleCodeSchema>>;
  is_current_user: boolean;
  joined_at: string;
  updated_at: string;
}

export async function listMembers(schoolUuid: UUID): Promise<SchoolMemberDto[]> {
  return membersApi.listMembers(schoolUuid);
}

export async function updateMember(
  schoolUuid: UUID,
  membershipUuid: UUID,
  rawValues: MemberLifecycleValues,
): Promise<SchoolMemberDto> {
  return membersApi.updateMember(schoolUuid, membershipUuid, rawValues);
}

export async function listInvitations(schoolUuid: UUID): Promise<InvitationDto[]> {
  return membersApi.listInvitations(schoolUuid);
}

export async function inviteMember(input: {
  school_uuid: UUID;
  email: string;
  role_code: string;
}): Promise<CreatedInvitationDto> {
  return membersApi.inviteMember(input);
}

export async function revokeInvitation(schoolUuid: UUID, invitationUuid: UUID): Promise<void> {
  return membersApi.revokeInvitation(schoolUuid, invitationUuid);
}
