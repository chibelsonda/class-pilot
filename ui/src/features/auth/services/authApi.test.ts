import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestPublicApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({
  requestApi: vi.fn(),
  requestPublicApi: mocks.requestPublicApi,
}));

import { register, signIn } from './authApi';

describe('backend authentication API', () => {
  beforeEach(() => {
    mocks.requestPublicApi.mockReset();
  });

  it('normalizes the backend session without exposing internal identifiers', async () => {
    mocks.requestPublicApi.mockResolvedValue({
      success: true,
      data: {
        access_token: 'synthetic-access-token',
        refresh_token: 'synthetic-refresh-token',
        expires_at: '2026-12-04T00:00:00Z',
        user: {
          uuid: '10000000-0000-4000-8000-000000000001',
          email: 'admin@example.test',
          display_name: 'Test Administrator',
          role: 'authenticated',
        },
      },
    });

    await expect(signIn('admin@example.test', 'synthetic-password')).resolves.toEqual({
      accessToken: 'synthetic-access-token',
      refreshToken: 'synthetic-refresh-token',
      expiresAt: '2026-12-04T00:00:00Z',
      user: {
        id: '10000000-0000-4000-8000-000000000001',
        email: 'admin@example.test',
        displayName: 'Test Administrator',
        role: 'authenticated',
      },
    });

    expect(mocks.requestPublicApi).toHaveBeenCalledWith(
      '/auth/login',
      expect.anything(),
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({ email: 'admin@example.test', password: 'synthetic-password' }),
      }),
    );
  });

  it('uses the backend snake_case contract when registering an account', async () => {
    mocks.requestPublicApi.mockResolvedValue({
      success: true,
      data: {
        access_token: 'synthetic-access-token',
        refresh_token: 'synthetic-refresh-token',
        expires_at: '2026-12-04T00:00:00Z',
        user: {
          uuid: '10000000-0000-4000-8000-000000000001',
          email: 'teacher@example.test',
          display_name: 'Test Teacher',
          role: 'authenticated',
        },
      },
    });

    await register('teacher@example.test', 'synthetic-password', 'Test Teacher');

    expect(mocks.requestPublicApi).toHaveBeenCalledWith(
      '/auth/register',
      expect.anything(),
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({
          email: 'teacher@example.test',
          password: 'synthetic-password',
          display_name: 'Test Teacher',
        }),
      }),
    );
  });
});
