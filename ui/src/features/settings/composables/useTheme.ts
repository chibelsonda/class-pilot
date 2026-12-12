import { createSharedComposable, useDark, useToggle } from '@vueuse/core';

export const useTheme = createSharedComposable(() => {
  const isDark = useDark({
    storageKey: 'classpilot-theme',
    initialValue: 'light',
  });
  const toggleTheme = useToggle(isDark);
  return { isDark, toggleTheme };
});
