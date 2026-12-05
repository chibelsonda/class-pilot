import { z } from 'zod';
import { uuidSchema, type UUID } from '@/shared/schemas/identifiers';

export const backendAuthUserSchema = z.object({
  uuid: uuidSchema,
  email: z.string().email(),
  display_name: z.string().min(1),
  role: z.string().min(1),
});

export const backendAuthSessionSchema = z.object({
  access_token: z.string().min(1),
  refresh_token: z.string().min(1),
  expires_at: z.string().min(1),
  user: backendAuthUserSchema,
});

export const backendAuthResponseSchema = z.object({
  success: z.literal(true),
  data: backendAuthSessionSchema,
});

export type BackendAuthUser = z.infer<typeof backendAuthUserSchema>;
export type BackendAuthSession = z.infer<typeof backendAuthSessionSchema>;

export interface AuthUser {
  id: UUID;
  email: string;
  displayName: string;
  role: string;
}

export interface AuthSession {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: AuthUser;
}

export function toAuthSession(session: BackendAuthSession): AuthSession {
  return {
    accessToken: session.access_token,
    refreshToken: session.refresh_token,
    expiresAt: session.expires_at,
    user: {
      id: session.user.uuid,
      email: session.user.email,
      displayName: session.user.display_name,
      role: session.user.role,
    },
  };
}

export const storedAuthSessionSchema = z.object({
  accessToken: z.string().min(1),
  refreshToken: z.string().min(1),
  expiresAt: z.string().min(1),
  user: z.object({
    id: uuidSchema,
    email: z.string().email(),
    displayName: z.string().min(1),
    role: z.string().min(1),
  }),
});
