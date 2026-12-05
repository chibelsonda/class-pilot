import { useStorage } from '@vueuse/core';

export const LIVE_UPDATES_STORAGE_KEY = 'classpilot-live-updates-enabled';

export function useLiveUpdatesPreference() {
  const liveUpdatesEnabled = useStorage(LIVE_UPDATES_STORAGE_KEY, true);

  return { liveUpdatesEnabled };
}
