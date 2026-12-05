import { z } from 'zod';
import { env } from './env';
import { getStoredAccessToken } from '@/features/auth/services/authSessionStorage';
import { refreshAuthenticatedSession } from '@/features/auth/services/authSessionRefresh';

const apiErrorSchema = z.object({
  success: z.literal(false),
  message: z.string(),
  errors: z.unknown().optional(),
});

const API_PREFIX = '/api/v1';

export class ApiError extends Error {
  constructor(
    message: string,
    readonly status: number,
    readonly code: string,
    readonly traceId: string | null,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

function apiUrl(path: string): string {
  if (!env.VITE_BACKEND_API_URL) {
    throw new Error('The ClassPilot backend is not configured.');
  }
  const normalizedPath = path.startsWith('/') ? path : `/${path}`;
  return `${env.VITE_BACKEND_API_URL.replace(/\/$/, '')}${API_PREFIX}${normalizedPath}`;
}

export async function requestApi<T>(
  path: string,
  responseSchema: z.ZodType<T>,
  init?: RequestInit,
): Promise<T> {
  const accessToken = await getAccessToken();

  return executeApiRequest(path, responseSchema, init, accessToken);
}

export async function requestPublicApi<T>(
  path: string,
  responseSchema: z.ZodType<T>,
  init?: RequestInit,
): Promise<T> {
  return executeApiRequest(path, responseSchema, init, null);
}

export async function requestBlobApi(path: string, init?: RequestInit): Promise<Blob> {
  const accessToken = await getAccessToken();

  return executeBlobRequest(path, init, accessToken);
}

async function getAccessToken(): Promise<string> {
  const accessToken = getStoredAccessToken();
  if (accessToken) return accessToken;

  const refreshed = await refreshAuthenticatedSession();
  const refreshedAccessToken = getStoredAccessToken();
  if (refreshed && refreshedAccessToken) return refreshedAccessToken;

  throw new ApiError('Authentication is required.', 401, 'AUTHENTICATION_REQUIRED', null);
}

async function executeApiRequest<T>(
  path: string,
  responseSchema: z.ZodType<T>,
  init: RequestInit | undefined,
  accessToken: string | null,
  canRefresh = true,
): Promise<T> {
  const headers = new Headers(init?.headers);
  headers.set('Accept', 'application/json');
  if (accessToken) headers.set('Authorization', `Bearer ${accessToken}`);

  const response = await fetch(apiUrl(path), {
    ...init,
    credentials: init?.credentials ?? 'include',
    headers,
  });

  if (response.status === 401 && accessToken && canRefresh) {
    const refreshed = await refreshAuthenticatedSession();
    if (refreshed) {
      const nextAccessToken = getStoredAccessToken();
      if (nextAccessToken && nextAccessToken !== accessToken) {
        return executeApiRequest(path, responseSchema, init, nextAccessToken, false);
      }
    }
  }

  const payload: unknown = await readPayload(response);

  if (!response.ok) {
    const parsedError = apiErrorSchema.safeParse(payload);
    if (parsedError.success) {
      const details = z
        .object({ code: z.string(), trace_id: z.string() })
        .safeParse(parsedError.data.errors);
      throw new ApiError(
        parsedError.data.message,
        response.status,
        details.success ? details.data.code : 'REQUEST_FAILED',
        details.success ? details.data.trace_id : null,
      );
    }
    throw new ApiError(
      'The backend request failed.',
      response.status,
      'BACKEND_REQUEST_FAILED',
      null,
    );
  }

  const parsed = responseSchema.safeParse(payload);
  if (!parsed.success) throw new Error('The backend returned an unexpected response.');
  return parsed.data;
}

async function executeBlobRequest(
  path: string,
  init: RequestInit | undefined,
  accessToken: string,
  canRefresh = true,
): Promise<Blob> {
  const headers = new Headers(init?.headers);
  headers.set('Accept', 'image/avif,image/webp,image/png,image/jpeg');
  headers.set('Authorization', `Bearer ${accessToken}`);
  const response = await fetch(apiUrl(path), {
    ...init,
    credentials: init?.credentials ?? 'include',
    headers,
  });

  if (response.status === 401 && canRefresh) {
    const refreshed = await refreshAuthenticatedSession();
    if (refreshed) {
      const nextAccessToken = getStoredAccessToken();
      if (nextAccessToken && nextAccessToken !== accessToken) {
        return executeBlobRequest(path, init, nextAccessToken, false);
      }
    }
  }

  if (!response.ok) {
    const payload = await readPayload(response);
    throw createApiError(response.status, payload);
  }

  return response.blob();
}

function createApiError(status: number, payload: unknown): ApiError {
  const parsedError = apiErrorSchema.safeParse(payload);
  if (parsedError.success) {
    const details = z
      .object({ code: z.string(), trace_id: z.string() })
      .safeParse(parsedError.data.errors);
    return new ApiError(
      parsedError.data.message,
      status,
      details.success ? details.data.code : 'REQUEST_FAILED',
      details.success ? details.data.trace_id : null,
    );
  }

  return new ApiError('The backend request failed.', status, 'BACKEND_REQUEST_FAILED', null);
}

async function readPayload(response: Response): Promise<unknown> {
  const body = await response.text();
  if (!body.trim()) return null;
  try {
    return JSON.parse(body) as unknown;
  } catch {
    return null;
  }
}
