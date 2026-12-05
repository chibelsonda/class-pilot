import { computed, onBeforeUnmount, ref, watch, type ComputedRef } from 'vue';
import { useQuery } from '@tanstack/vue-query';
import { isBackendTeachersEnabled } from '@/shared/lib/env';
import type { UUID } from '@/shared/schemas/identifiers';
import { getMediaObjectUrl, mediaAssetPath } from '@/shared/lib/mediaApi';
import { listAllTeachers } from '../services/teachersService';

export function useTeacherPhotoUrls(schoolUuid: ComputedRef<UUID | null>) {
  const teacherPhotosQuery = useQuery({
    queryKey: computed(() => ['teachers', schoolUuid.value, 'all']),
    queryFn: () => {
      if (!schoolUuid.value) throw new Error('Select an active school first.');
      return listAllTeachers(schoolUuid.value);
    },
    enabled: computed(() => Boolean(isBackendTeachersEnabled && schoolUuid.value)),
    staleTime: 45 * 60 * 1000,
  });

  const teacherPhotoUrlByUuid = ref(new Map<string, string>());
  let requestSequence = 0;

  watch(
    [() => teacherPhotosQuery.data.value, schoolUuid],
    async ([teachers, currentSchoolUuid]) => {
      const sequence = ++requestSequence;
      for (const url of teacherPhotoUrlByUuid.value.values()) URL.revokeObjectURL(url);
      teacherPhotoUrlByUuid.value = new Map();
      if (!teachers || !currentSchoolUuid) return;

      const entries = await Promise.all(
        teachers.map(async (teacher) => {
          const assetUuid = teacher.photo_asset_uuid;
          if (!assetUuid) return null;
          try {
            const url = await getMediaObjectUrl(mediaAssetPath(currentSchoolUuid, assetUuid));
            return [teacher.uuid, url] as const;
          } catch {
            return null;
          }
        }),
      );
      if (sequence !== requestSequence) {
        for (const entry of entries) if (entry) URL.revokeObjectURL(entry[1]);
        return;
      }
      teacherPhotoUrlByUuid.value = new Map(
        entries.filter((entry): entry is readonly [string, string] => entry !== null),
      );
    },
    { immediate: true },
  );

  onBeforeUnmount(() => {
    requestSequence += 1;
    for (const url of teacherPhotoUrlByUuid.value.values()) URL.revokeObjectURL(url);
  });

  function teacherPhotoUrlFor(teacherUuid: string): string | null {
    return teacherPhotoUrlByUuid.value.get(teacherUuid) ?? null;
  }

  return { teacherPhotosQuery, teacherPhotoUrlFor };
}
