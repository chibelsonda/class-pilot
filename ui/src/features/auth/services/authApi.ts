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

export async function refreshSession(): Promise<AuthSession> {
  const response = await requestPublicApi(
    '/auth/refresh',
    backendAuthResponseSchema,
    { method: 'POST' },
  );
  return toAuthSession(response.data);
}

export async function signOut(): Promise<void> {
  await requestApi('/auth/logout', successResponseSchema, { method: 'POST' });
}

export async function requestPasswordReset(email: string): Promise<void> {
  await requestPublicApi(
    '/auth/forgot-password',
    successResponseSchema,
    createJsonRequest({ email }),
  );
}

export async function resetPassword(
  token: string,
  password: string,
  passwordConfirmation: string,
): Promise<void> {
  await requestPublicApi(
    '/auth/reset-password',
    successResponseSchema,
    createJsonRequest({
      token,
      password,
      password_confirmation: passwordConfirmation,
    }),
  );
}

function createJsonRequest(body: unknown): RequestInit {
  return {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  };
}
