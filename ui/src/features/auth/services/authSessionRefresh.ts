type AuthSessionRefreshHandler = () => Promise<boolean>;

let handler: AuthSessionRefreshHandler | null = null;
let refreshInFlight: Promise<boolean> | null = null;

export function registerAuthSessionRefreshHandler(
  nextHandler: AuthSessionRefreshHandler | null,
): void {
  handler = nextHandler;
}

export function refreshAuthenticatedSession(): Promise<boolean> {
  if (!handler) return Promise.resolve(false);

  refreshInFlight ??= handler().finally(() => {
    refreshInFlight = null;
  });

  return refreshInFlight;
}
