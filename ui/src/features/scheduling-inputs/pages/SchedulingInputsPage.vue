<script setup lang="ts">
import { computed } from 'vue';
import { useContextStore } from '@/features/settings/stores/context';
import type { SchedulingInputKind } from '../schemas/input';
import SchedulingShiftsView from './SchedulingShiftsView.vue';
import TeacherAvailabilityView from './TeacherAvailabilityView.vue';
import TeachingAssignmentsView from './TeachingAssignmentsView.vue';
import SchedulingReadinessView from './SchedulingReadinessView.vue';

const props = defineProps<{ kind: SchedulingInputKind }>();
const context = useContextStore();
const views = {
  shifts: SchedulingShiftsView,
  availability: TeacherAvailabilityView,
  assignments: TeachingAssignmentsView,
  readiness: SchedulingReadinessView,
};
const view = computed(() => views[props.kind]);
const scope = computed(() => `${props.kind}:${context.activeSchoolUuid}:${context.activeTermUuid}`);
</script>

<template>
  <component :is="view" :key="scope" />
</template>
