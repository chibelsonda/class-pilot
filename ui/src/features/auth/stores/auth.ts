import { computed, ref } from 'vue';
import { defineStore } from 'pinia';
import { isAuthConfigured, isBackendConfigured } from '@/shared/lib/env';
import { ApiError } from '@/shared/lib/apiClient';
import * as authApi from '../services/authApi';
import {
  AUTH_SESSION_STORAGE_KEY,
  clearAuthSession,
  readAuthSession,
  writeAuthSession,
} from '../services/authSessionStorage';
import {
  refreshAuthenticatedSession,
  registerAuthSessionRefreshHandler,
} from '../services/authSessionRefresh';
import type { AuthSession, AuthUser } from '../schemas/backendAuth';

type AuthEvent = 'PASSWORD_RECOVERY' | null;

const refreshLeadTimeMs = 60_000;
const refreshRetryDelayMs = 30_000;
let refreshTimer: ReturnType<typeof setTimeout> | null = null;

export const useAuthStore = defineStore('auth', () => {
  const session = ref<AuthSession | null>(null);
  const initialized = ref(false);
  const authEvent = ref<AuthEvent>(null);
  let initialization: Promise<void> | null = null;

  const user = computed<AuthUser | null>(() => session.value?.user ?? null);
  const isAuthenticated = computed(() => Boolean(user.value));
  const displayName = computed(
    () => user.value?.displayName ?? user.value?.email.split('@')[0] ?? 'ClassPilot user',
  );
  const initials = computed(() =>
    displayName.value
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part[0]?.toUpperCase() ?? '')
      .join(''),
  );

  registerAuthSessionRefreshHandler(refreshBackendSession);

  if (typeof document !== 'undefined') {
    document.addEventListener('visibilitychange', handleVisibilityChange);
  }
  if (typeof window !== 'undefined') {
    window.addEventListener('storage', handleStorageChange);
  }

  async function initialize(): Promise<void> {
    if (initialized.value) return;
    if (!isBackendConfigured) {
      initialized.value = true;
      return;
    }
    initialization ??= initializeBackend().catch((error: unknown) => {
      initialization = null;
      initialized.value = true;
      throw error;
    });
    return initialization;
  }

  async function signIn(email: string, password: string): Promise<void> {
    if (!isBackendConfigured) throw new Error('The local backend is not configured.');
    setBackendSession(await authApi.signIn(email, password));
  }

  async function signUp(
    email: string,
    password: string,
    displayNameValue: string,
    _redirectPath?: string | null,
  ): Promise<boolean> {
    void _redirectPath;
    if (!isBackendConfigured) throw new Error('The local backend is not configured.');
    setBackendSession(await authApi.register(email, password, displayNameValue));
    return true;
  }

  function requestPasswordReset(email: string): Promise<void> {
    void email;
    return Promise.reject(
      new Error('Password recovery is not available in the local backend yet.'),
    );
  }

  function updatePassword(password: string): Promise<void> {
    void password;
    return Promise.reject(
      new Error('Password recovery is not available in the local backend yet.'),
    );
  }

  async function signOut(): Promise<void> {
    if (session.value) {
      try {
        await authApi.signOut();
      } finally {
        clearBackendSession();
      }
      return;
    }
    clearBackendSession();
  }

  async function initializeBackend(): Promise<void> {
    const stored = readAuthSession();
    if (!stored) {
      initialized.value = true;
      return;
    }
    if (new Date(stored.expiresAt).getTime() <= Date.now()) {
      const refreshed = await refreshBackendSession();
      if (!refreshed) {
        const preservedSession = readAuthSession();
        if (preservedSession) {
          session.value = preservedSession;
          scheduleRefreshRetry();
        }
      }
    } else {
      session.value = stored;
      scheduleSessionRefresh(stored);
    }
    initialized.value = true;
  }

  function setBackendSession(nextSession: AuthSession): void {
    session.value = nextSession;
    writeAuthSession(nextSession);
    scheduleSessionRefresh(nextSession);
    initialized.value = true;
  }

  function clearBackendSession(): void {
    clearRefreshTimer();
    clearAuthSession();
    session.value = null;
  }

  async function refreshBackendSession(): Promise<boolean> {
    const current = readAuthSession() ?? session.value;
    if (!current) return false;

    try {
      setBackendSession(await authApi.refreshSession(current.refreshToken));
      return true;
    } catch (error: unknown) {
      const invalidRefreshToken =
        error instanceof ApiError && (error.status === 401 || error.status === 422);
      if (invalidRefreshToken) {
        const latestSession = readAuthSession();
        if (latestSession && latestSession.refreshToken !== current.refreshToken) {
          session.value = latestSession;
          scheduleSessionRefresh(latestSession);
          return true;
        }
        clearBackendSession();
      }
      return false;
    }
  }

  function scheduleSessionRefresh(nextSession: AuthSession): void {
    clearRefreshTimer();
    const expiresAt = new Date(nextSession.expiresAt).getTime();
    const delay = Math.max(expiresAt - Date.now() - refreshLeadTimeMs, 1_000);
    refreshTimer = setTimeout(() => {
      refreshTimer = null;
      void refreshAuthenticatedSession().then((refreshed) => {
        if (!refreshed && readAuthSession()) scheduleRefreshRetry();
      });
    }, delay);
  }

  function scheduleRefreshRetry(): void {
    clearRefreshTimer();
    refreshTimer = setTimeout(() => {
      refreshTimer = null;
      void refreshAuthenticatedSession().then((refreshed) => {
        if (refreshed) return;
        if (readAuthSession()) scheduleRefreshRetry();
      });
    }, refreshRetryDelayMs);
  }

  function clearRefreshTimer(): void {
    if (refreshTimer) clearTimeout(refreshTimer);
    refreshTimer = null;
  }

  function handleVisibilityChange(): void {
    if (document.visibilityState !== 'visible') return;

    const current = readAuthSession() ?? session.value;
    if (!current) return;
    if (new Date(current.expiresAt).getTime() <= Date.now() + refreshLeadTimeMs) {
      void refreshAuthenticatedSession().then((refreshed) => {
        if (!refreshed && readAuthSession()) scheduleRefreshRetry();
      });
    } else {
      scheduleSessionRefresh(current);
    }
  }

  function handleStorageChange(event: StorageEvent): void {
    if (event.key !== AUTH_SESSION_STORAGE_KEY) return;

    const nextSession = readAuthSession();
    if (!nextSession) {
      clearRefreshTimer();
      session.value = null;
      return;
    }

    session.value = nextSession;
    scheduleSessionRefresh(nextSession);
  }

  return {
    session,
    initialized,
    authEvent,
    user,
    isAuthenticated,
    displayName,
    initials,
    isAuthConfigured: computed(() => isAuthConfigured),
    initialize,
    signIn,
    signUp,
    requestPasswordReset,
    updatePassword,
    signOut,
  };
});
