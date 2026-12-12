import { computed, type Ref } from 'vue';
import { useQuery } from '@tanstack/vue-query';
import { getReadiness } from '../services/schedulingInputsService';

export function useSchedulingReadiness(
  schoolUuid: Ref<string | null>,
  termUuid: Ref<string | null>,
  enabled = true,
) {
  return useQuery({
    queryKey: computed(() => ['scheduling-readiness', schoolUuid.value, termUuid.value]),
    queryFn: ({ queryKey: [, school, term] }) => {
      if (!school || !term) throw new Error('Select a school and academic term.');
      return getReadiness(school, term);
    },
    enabled: computed(() => enabled && Boolean(schoolUuid.value && termUuid.value)),
  });
}
