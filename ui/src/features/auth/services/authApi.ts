import { z } from 'zod';
import { backendAuthResponseSchema, toAuthSession, type AuthSession } from '../schemas/backendAuth';
import { requestApi, requestPublicApi } from '@/shared/lib/apiClient';

const successResponseSchema = z.object({ success: z.literal(true) });

export async function signIn(email: string, password: string): Promise<AuthSession> {
  const response = await requestPublicApi(
    '/auth/login',
    backendAuthResponseSchema,
    createJsonRequest({ email, password }),
  );
  return toAuthSession(response.data);
}

export async function register(
  email: string,
  password: string,
  displayName: string,
): Promise<AuthSession> {
  const response = await requestPublicApi(
    '/auth/register',
    backendAuthResponseSchema,
    createJsonRequest({ email, password, display_name: displayName }),
  );
  return toAuthSession(response.data);
}

export async function refreshSession(refreshToken: string): Promise<AuthSession> {
  const response = await requestPublicApi(
    '/auth/refresh',
    backendAuthResponseSchema,
    createJsonRequest({ refresh_token: refreshToken }),
  );
  return toAuthSession(response.data);
}

export async function signOut(): Promise<void> {
  await requestApi('/auth/logout', successResponseSchema, { method: 'POST' });
}

function createJsonRequest(body: unknown): RequestInit {
  return {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  };
}
