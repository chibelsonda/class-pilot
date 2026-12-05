import { onBeforeUnmount, readonly, ref, watch, type ComputedRef } from 'vue';
import { getMediaObjectUrl } from '@/shared/lib/mediaApi';

export function useMediaObjectUrl(path: ComputedRef<string | null>) {
  const objectUrl = ref<string | null>(null);
  let requestSequence = 0;

  watch(
    path,
    async (nextPath) => {
      const sequence = ++requestSequence;
      if (objectUrl.value) URL.revokeObjectURL(objectUrl.value);
      objectUrl.value = null;
      if (!nextPath) return;

      try {
        const nextObjectUrl = await getMediaObjectUrl(nextPath);
        if (sequence !== requestSequence) {
          URL.revokeObjectURL(nextObjectUrl);
          return;
        }
        objectUrl.value = nextObjectUrl;
      } catch {
        if (sequence === requestSequence) objectUrl.value = null;
      }
    },
    { immediate: true },
  );

  onBeforeUnmount(() => {
    requestSequence += 1;
    if (objectUrl.value) URL.revokeObjectURL(objectUrl.value);
  });

  return { objectUrl: readonly(objectUrl) };
}
