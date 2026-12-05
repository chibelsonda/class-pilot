import { effectScope } from 'vue';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { useTheme } from './useTheme';

function useDarkSystemPreference(): void {
  vi.stubGlobal(
    'matchMedia',
    vi.fn().mockImplementation((query: string) => ({
      matches: query === '(prefers-color-scheme: dark)',
      media: query,
      onchange: null,
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      addListener: vi.fn(),
      removeListener: vi.fn(),
      dispatchEvent: vi.fn(),
    })),
  );
}

afterEach(() => {
  localStorage.clear();
  document.documentElement.classList.remove('dark');
  vi.unstubAllGlobals();
});

describe('useTheme', () => {
  it('defaults to light mode even when the operating system prefers dark mode', () => {
    useDarkSystemPreference();
    const scope = effectScope();
    const isDark = scope.run(() => useTheme().isDark);

    expect(isDark?.value).toBe(false);
    expect(document.documentElement.classList.contains('dark')).toBe(false);
    scope.stop();
  });

  it('preserves a saved dark-mode preference', () => {
    localStorage.setItem('classpilot-theme', 'dark');
    const scope = effectScope();
    const isDark = scope.run(() => useTheme().isDark);

    expect(isDark?.value).toBe(true);
    expect(document.documentElement.classList.contains('dark')).toBe(true);
    scope.stop();
  });
});
