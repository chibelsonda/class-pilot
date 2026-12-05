import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';
import { schoolRoleCodeSchema } from './member';

export const backendSchoolMemberSchema = z.object({
  membership_uuid: uuidSchema,
  display_name: z.string().min(1),
  email: z.string().email(),
  status: z.enum(['active', 'suspended']),
  role_codes: z.array(schoolRoleCodeSchema).min(1),
  is_current_user: z.boolean(),
  joined_at: z.string(),
  updated_at: z.string(),
});

export const backendInvitationSchema = z.object({
  invitation_uuid: uuidSchema,
  email: z.string().email(),
  role_code: z.string(),
  status: z.string(),
  expires_at: z.string(),
  created_at: z.string(),
  delivery_status: z.enum(['not_requested', 'pending', 'sent', 'failed']),
  delivery_attempts: z.number().int().min(0).max(5),
  last_delivery_at: z.string().nullable(),
  delivered_at: z.string().nullable(),
  last_delivery_error: z.string().nullable(),
});

export const backendCreatedInvitationSchema = z.object({
  invitation_uuid: uuidSchema,
  email: z.string().email(),
  role_code: z.string(),
  expires_at: z.string(),
  claim_code: z.string().length(48),
  delivery_status: z.enum(['pending', 'sent', 'failed']),
  delivery_error_code: z.string().nullable(),
});

export const backendInvitationMutationSchema = z.object({
  invitation_uuid: uuidSchema,
  status: z.string(),
});
