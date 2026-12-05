import { useDark, useToggle } from '@vueuse/core';

export function useTheme() {
  const isDark = useDark({
    storageKey: 'classpilot-theme',
    initialValue: 'light',
  });
  const toggleTheme = useToggle(isDark);
  return { isDark, toggleTheme };
}
