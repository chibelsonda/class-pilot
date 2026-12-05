import type { AuthSession } from '../schemas/backendAuth';

let inMemorySession: AuthSession | null = null;

export function readAuthSession(): AuthSession | null {
  return inMemorySession;
}

export function writeAuthSession(session: AuthSession): void {
  inMemorySession = session;
}

export function clearAuthSession(): void {
  inMemorySession = null;
}

export function getStoredAccessToken(): string | null {
  return inMemorySession?.accessToken ?? null;
}
