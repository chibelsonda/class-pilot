<script setup lang="ts">
import { computed } from 'vue';
import type { ScheduleVersionApiRow } from '@/shared/types/database';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';

const props = defineProps<{
  version: ScheduleVersionApiRow;
  versions: readonly ScheduleVersionApiRow[];
  canValidate?: boolean;
  validating?: boolean;
}>();
const emit = defineEmits<{ validate: [] }>();

const currentDraft = computed(() =>
  props.versions.find(
    (candidate) =>
      candidate.version_number > props.version.version_number &&
      candidate.inputs_stale === false &&
      (candidate.status === 'draft' || candidate.status === 'changes_requested'),
  ),
);

const nextDraftLink = computed(() =>
  currentDraft.value
    ? { name: 'timetable', query: { version: currentDraft.value.version_uuid } }
    : { name: 'scheduler' },
);
const nextDraftLabel = computed(() =>
  currentDraft.value
    ? `Open current draft (Version ${currentDraft.value.version_number})`
    : 'Generate a current draft',
);
</script>

<template>
  <AppAlert
    v-if="version.inputs_stale && version.inputs_unverified === false"
    tone="warning"
    role="status"
    class="mt-3"
  >
    Scheduling inputs have changed since this version was generated.
    <RouterLink :to="nextDraftLink" class="underline">{{ nextDraftLabel }}</RouterLink>
  </AppAlert>
  <div v-else-if="version.inputs_stale" class="mt-3 flex flex-wrap items-center gap-3 text-sm">
    <StatusBadge>Read-only</StatusBadge>
    <BaseButton
      v-if="canValidate && version.inputs_unverified"
      size="sm"
      variant="secondary"
      :disabled="validating"
      @click="emit('validate')"
    >
      {{ validating ? 'Validating draft…' : 'Validate draft' }}
    </BaseButton>
    <RouterLink :to="nextDraftLink" class="text-brand-700 underline dark:text-brand-300">
      {{ nextDraftLabel }}
    </RouterLink>
  </div>
</template>
