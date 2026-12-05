import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  completeNavigationProgress,
  navigationProgress,
  resetNavigationProgress,
  startNavigationProgress,
} from './navigationProgress';

describe('navigationProgress', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    vi.setSystemTime(new Date('2026-12-02T00:00:00Z'));
    resetNavigationProgress();
  });

  afterEach(() => {
    resetNavigationProgress();
    vi.useRealTimers();
  });

  it('keeps fast navigations visible long enough to be perceived', () => {
    startNavigationProgress();
    completeNavigationProgress();

    expect(navigationProgress.visible.value).toBe(true);
    expect(navigationProgress.completing.value).toBe(false);

    vi.advanceTimersByTime(180);
    expect(navigationProgress.completing.value).toBe(true);

    vi.advanceTimersByTime(140);
    expect(navigationProgress.visible.value).toBe(false);
    expect(navigationProgress.completing.value).toBe(false);
  });

  it('cancels a pending completion when a new navigation starts', () => {
    startNavigationProgress();
    completeNavigationProgress();
    vi.advanceTimersByTime(100);

    startNavigationProgress();
    vi.advanceTimersByTime(220);

    expect(navigationProgress.visible.value).toBe(true);
    expect(navigationProgress.completing.value).toBe(false);

    completeNavigationProgress();
    vi.advanceTimersByTime(1);
    expect(navigationProgress.completing.value).toBe(true);
    vi.advanceTimersByTime(140);
    expect(navigationProgress.visible.value).toBe(false);
  });
});
