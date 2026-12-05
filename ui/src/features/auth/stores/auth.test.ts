import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { createPinia, setActivePinia } from 'pinia';

const mocks = vi.hoisted(() => ({
  refreshSession: vi.fn(),
  signIn: vi.fn(),
  signOut: vi.fn(),
}));

vi.mock('@/shared/lib/env', () => ({
  isAuthConfigured: true,
  isBackendConfigured: true,
}));
vi.mock('../services/authApi', () => mocks);

import { useAuthStore } from './auth';
import type { AuthSession } from '../schemas/backendAuth';

function createSession(expiresAt: string, accessToken: string): AuthSession {
  return {
    accessToken,
    expiresAt,
    user: {
      id: '10000000-0000-4000-8000-000000000001',
      email: 'teacher@example.test',
      displayName: 'Test Teacher',
      role: 'authenticated',
    },
  };
}

describe('authentication session lifetime', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-12-04T00:00:00Z'));
    mocks.refreshSession.mockReset();
    mocks.signIn.mockReset();
    mocks.signOut.mockReset().mockResolvedValue(undefined);
    setActivePinia(createPinia());
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('refreshes the access token one minute before expiry', async () => {
    const initialSession = createSession('2026-12-04T00:02:00.000Z', 'initial-access-token');
    const refreshedSession = createSession('2026-12-04T01:02:00.000Z', 'refreshed-access-token');
    mocks.signIn.mockResolvedValue(initialSession);
    mocks.refreshSession.mockResolvedValue(refreshedSession);

    const auth = useAuthStore();
    await auth.signIn('teacher@example.test', 'synthetic-password');

    await vi.advanceTimersByTimeAsync(60_000);

    expect(mocks.refreshSession).toHaveBeenCalledWith();
    expect(auth.session?.accessToken).toBe('refreshed-access-token');

    await auth.signOut();
  });

  it('keeps the session recoverable when startup refresh meets a temporary failure', async () => {
    mocks.refreshSession.mockRejectedValue(new Error('backend temporarily unavailable'));

    const auth = useAuthStore();
    await auth.initialize();

    expect(auth.isAuthenticated).toBe(false);
    expect(auth.session).toBeNull();

    await auth.signOut();
  });
});
