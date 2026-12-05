import { effectScope, nextTick } from 'vue';
import { afterEach, describe, expect, it } from 'vitest';
import { LIVE_UPDATES_STORAGE_KEY, useLiveUpdatesPreference } from './useLiveUpdatesPreference';

afterEach(() => {
  localStorage.clear();
});

describe('useLiveUpdatesPreference', () => {
  it('enables live updates by default', () => {
    const scope = effectScope();
    const preference = scope.run(() => useLiveUpdatesPreference());

    expect(preference?.liveUpdatesEnabled.value).toBe(true);
    scope.stop();
  });

  it('persists and synchronizes the disabled preference', async () => {
    const firstScope = effectScope();
    const secondScope = effectScope();
    const first = firstScope.run(() => useLiveUpdatesPreference());
    const second = secondScope.run(() => useLiveUpdatesPreference());

    if (!first || !second) throw new Error('Live update preferences were not created.');
    first.liveUpdatesEnabled.value = false;
    await nextTick();

    expect(localStorage.getItem(LIVE_UPDATES_STORAGE_KEY)).toBe('false');
    expect(second.liveUpdatesEnabled.value).toBe(false);
    firstScope.stop();
    secondScope.stop();
  });
});
