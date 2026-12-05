import { describe, expect, it, vi } from 'vitest';
import { subscribeToSchedulingInputChanges } from './schedulingRealtime';

describe('local scheduling updates', () => {
  it('reports that realtime is unavailable instead of opening a hosted channel', () => {
    const onError = vi.fn();
    const unsubscribe = subscribeToSchedulingInputChanges(
      '10000000-0000-4000-8000-000000000001',
      '20000000-0000-4000-8000-000000000001',
      vi.fn(),
      onError,
    );

    expect(onError).toHaveBeenCalledWith(
      'Live scheduling updates are not available in the local backend yet.',
    );
    expect(unsubscribe()).toBeUndefined();
  });
});
