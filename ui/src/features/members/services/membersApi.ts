import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendCreatedInvitationSchema,
  backendInvitationMutationSchema,
  backendInvitationSchema,
  backendSchoolMemberSchema,
} from '../schemas/backendMembers';
import { memberLifecycleSchema, type MemberLifecycleValues } from '../schemas/member';
import type { CreatedInvitationDto, InvitationDto, SchoolMemberDto } from './membersService';

const membersResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendSchoolMemberSchema),
});
const memberResponseSchema = z.object({
  success: z.literal(true),
  data: backendSchoolMemberSchema,
});
const invitationsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendInvitationSchema),
});
const createdInvitationResponseSchema = z.object({
  success: z.literal(true),
  data: backendCreatedInvitationSchema,
});
const mutationResponseSchema = z.object({
  success: z.literal(true),
  data: backendInvitationMutationSchema,
});

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listMembers(schoolUuid: string): Promise<SchoolMemberDto[]> {
  const response = await requestApi(`/schools/${schoolUuid}/members`, membersResponseSchema);
  return response.data;
}

export async function updateMember(
  schoolUuid: string,
  membershipUuid: string,
  rawValues: MemberLifecycleValues,
): Promise<SchoolMemberDto> {
  const values = memberLifecycleSchema.parse(rawValues);
  const response = await requestApi(
    `/schools/${schoolUuid}/members/${membershipUuid}`,
    memberResponseSchema,
    { method: 'PUT', ...jsonRequest({ role_codes: values.role_codes, status: values.status }) },
  );
  return response.data;
}

export async function listInvitations(schoolUuid: string): Promise<InvitationDto[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/invitations`,
    invitationsResponseSchema,
  );
  return response.data;
}

export async function inviteMember(input: {
  school_uuid: string;
  email: string;
  role_code: string;
}): Promise<CreatedInvitationDto> {
  const response = await requestApi(
    `/schools/${input.school_uuid}/invitations`,
    createdInvitationResponseSchema,
    {
      method: 'POST',
      ...jsonRequest({ email: input.email, role_code: input.role_code, expires_in_days: 7 }),
    },
  );
  return response.data;
}

export async function revokeInvitation(schoolUuid: string, invitationUuid: string): Promise<void> {
  await requestApi(
    `/schools/${schoolUuid}/invitations/${invitationUuid}`,
    z.object({ success: z.literal(true), data: mutationResponseSchema.shape.data }),
    { method: 'DELETE' },
  );
}
