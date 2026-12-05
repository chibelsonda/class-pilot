import { beforeEach, describe, expect, it, vi } from 'vitest';
import { z } from 'zod';

const mocks = vi.hoisted(() => ({
  getStoredAccessToken: vi.fn(),
  refreshAuthenticatedSession: vi.fn(),
}));

vi.mock('@/features/auth/services/authSessionStorage', () => ({
  getStoredAccessToken: mocks.getStoredAccessToken,
}));
vi.mock('@/features/auth/services/authSessionRefresh', () => ({
  refreshAuthenticatedSession: mocks.refreshAuthenticatedSession,
}));

import { ApiError, requestApi } from './apiClient';

const responseSchema = z.object({
  success: z.literal(true),
  data: z.object({ ready: z.boolean() }),
});

describe('backend HTTP client', () => {
  beforeEach(() => {
    mocks.getStoredAccessToken.mockReset();
    mocks.refreshAuthenticatedSession.mockReset();
    vi.restoreAllMocks();
  });

  it('sends the current backend access token and validates the response', async () => {
    mocks.getStoredAccessToken.mockReturnValue('synthetic-access-token');
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValue(
        new Response(JSON.stringify({ success: true, data: { ready: true } }), { status: 200 }),
      );
    vi.stubGlobal('fetch', fetchMock);

    await expect(requestApi('/health', responseSchema)).resolves.toEqual({
      success: true,
      data: { ready: true },
    });

    expect(fetchMock).toHaveBeenCalledWith(
      'http://localhost:5000/api/v1/health',
      expect.any(Object),
    );
    const request = fetchMock.mock.calls[0]?.[1];
    const headers = new Headers(request?.headers);
    expect(headers.get('Accept')).toBe('application/json');
    expect(headers.get('Authorization')).toBe('Bearer synthetic-access-token');
  });

  it('maps sanitized backend errors without exposing the response implementation', async () => {
    mocks.getStoredAccessToken.mockReturnValue('synthetic-access-token');
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        new Response(
          JSON.stringify({
            success: false,
            message: 'You are not authorized to access this resource.',
            errors: { code: 'FORBIDDEN', trace_id: 'test-trace' },
          }),
          { status: 403 },
        ),
      ),
    );

    const error = await requestApi('/schools', responseSchema).catch((caught: unknown) => caught);

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({
      status: 403,
      code: 'FORBIDDEN',
      traceId: 'test-trace',
    });
  });

  it('refreshes once and retries when an access token expires during a request', async () => {
    mocks.getStoredAccessToken
      .mockReturnValueOnce('expired-access-token')
      .mockReturnValueOnce('refreshed-access-token');
    mocks.refreshAuthenticatedSession.mockResolvedValue(true);
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ success: true, data: { ready: true } }), { status: 200 }),
      );
    vi.stubGlobal('fetch', fetchMock);

    await expect(requestApi('/health', responseSchema)).resolves.toEqual({
      success: true,
      data: { ready: true },
    });

    expect(mocks.refreshAuthenticatedSession).toHaveBeenCalledOnce();
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(new Headers(fetchMock.mock.calls[1]?.[1]?.headers).get('Authorization')).toBe(
      'Bearer refreshed-access-token',
    );
  });

  it('refreshes before a request when the stored access token is unavailable', async () => {
    mocks.getStoredAccessToken
      .mockReturnValueOnce(null)
      .mockReturnValueOnce('refreshed-access-token');
    mocks.refreshAuthenticatedSession.mockResolvedValue(true);
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValue(
        new Response(JSON.stringify({ success: true, data: { ready: true } }), { status: 200 }),
      );
    vi.stubGlobal('fetch', fetchMock);

    await expect(requestApi('/health', responseSchema)).resolves.toEqual({
      success: true,
      data: { ready: true },
    });

    expect(mocks.refreshAuthenticatedSession).toHaveBeenCalledOnce();
    expect(new Headers(fetchMock.mock.calls[0]?.[1]?.headers).get('Authorization')).toBe(
      'Bearer refreshed-access-token',
    );
  });
});
