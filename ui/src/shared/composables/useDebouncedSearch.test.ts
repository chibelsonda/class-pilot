import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { effectScope } from 'vue';
import { useDebouncedSearch } from './useDebouncedSearch';

describe('useDebouncedSearch', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('normalizes and applies search text after the debounce delay', () => {
    const onSearch = vi.fn();
    const scope = effectScope();
    const state = scope.run(() => useDebouncedSearch({ delay: 300, onSearch }))!;

    state.searchInput.value = '  Ada Lovelace  ';
    vi.advanceTimersByTime(299);

    expect(state.search.value).toBe('');
    expect(onSearch).not.toHaveBeenCalled();

    vi.advanceTimersByTime(1);

    expect(state.search.value).toBe('Ada Lovelace');
    expect(onSearch).toHaveBeenCalledOnce();
    expect(onSearch).toHaveBeenCalledWith('Ada Lovelace');
    scope.stop();
  });

  it('cancels pending work when search state is reset', () => {
    const onSearch = vi.fn();
    const scope = effectScope();
    const state = scope.run(() => useDebouncedSearch({ onSearch }))!;

    state.searchInput.value = 'pending';
    state.resetSearch();
    vi.runAllTimers();

    expect(state.searchInput.value).toBe('');
    expect(state.search.value).toBe('');
    expect(onSearch).not.toHaveBeenCalled();
    scope.stop();
  });
});
