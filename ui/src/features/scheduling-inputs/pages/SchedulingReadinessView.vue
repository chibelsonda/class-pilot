<script setup lang="ts">
import { computed } from 'vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import SchedulingInputsLayout from '../components/SchedulingInputsLayout.vue';
import { useSchedulingInputContext } from '../composables/useSchedulingInputContext';
import { CheckCircle2, RefreshCw } from 'lucide-vue-next';
import { useSchedulingReadiness } from '../composables/useSchedulingReadiness';
const { schoolUuid, termUuid } = useSchedulingInputContext();
const readinessColumns = [
  { key: 'code', label: 'Check' },
  { key: 'message', label: 'Message' },
  { key: 'severity', label: 'Severity' },
] as const;
const readinessQuery = useSchedulingReadiness(schoolUuid, termUuid);
const readinessErrors = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'error').length ?? 0,
);
const readinessWarnings = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'warning').length ?? 0,
);
</script>

<template>
  <SchedulingInputsLayout
    title="Scheduling readiness"
    description="Resolve blocking data issues before schedule generation."
    :has-term="Boolean(termUuid)"
    :is-loading="readinessQuery.isLoading.value"
    :load-error="readinessQuery.error.value?.message"
  >
    <template #actions>
      <BaseButton variant="secondary" @click="readinessQuery.refetch()"
        ><RefreshCw :size="16" />Run checks</BaseButton
      >
    </template>
    <div class="grid gap-4 sm:grid-cols-3">
      <div
        class="rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
      >
        <p class="text-sm font-normal text-slate-500">Blocking errors</p>
        <p class="mt-3 text-3xl font-bold text-red-700 dark:text-red-300">{{ readinessErrors }}</p>
      </div>
      <div
        class="rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
      >
        <p class="text-sm font-normal text-slate-500">Warnings</p>
        <p class="mt-3 text-3xl font-bold text-amber-700 dark:text-amber-300">
          {{ readinessWarnings }}
        </p>
      </div>
      <div
        class="rounded-xl border border-slate-200 bg-white p-5 shadow-sm dark:border-slate-800 dark:bg-slate-900"
      >
        <p class="text-sm font-normal text-slate-500">Status</p>
        <div class="mt-3">
          <StatusBadge :tone="readinessErrors ? 'danger' : 'success'">{{
            readinessErrors ? 'Not ready' : 'Ready to generate'
          }}</StatusBadge>
        </div>
      </div>
    </div>
    <DataTable
      v-if="readinessQuery.data.value?.length"
      class="mt-6"
      caption="Scheduling readiness checks"
      :columns="readinessColumns"
      :total-label="`${readinessQuery.data.value.length} check${readinessQuery.data.value.length === 1 ? '' : 's'}`"
    >
      <tr
        v-for="diagnostic in readinessQuery.data.value"
        :key="`${diagnostic.code}-${diagnostic.entity_uuid}`"
      >
        <td class="px-5 py-4 font-semibold capitalize text-slate-900 dark:text-white">
          {{ diagnostic.code.replaceAll('_', ' ') }}
        </td>
        <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
          {{ diagnostic.message }}
        </td>
        <td class="px-5 py-4">
          <StatusBadge :tone="diagnostic.severity === 'error' ? 'danger' : 'warning'">
            {{ diagnostic.severity }}
          </StatusBadge>
        </td>
      </tr>
    </DataTable>
    <div
      v-else
      class="mt-6 flex items-center gap-3 rounded-xl border border-emerald-200 bg-emerald-50 p-5 text-emerald-900 dark:border-emerald-900 dark:bg-emerald-950/45 dark:text-emerald-100"
    >
      <CheckCircle2 :size="22" />
      <div>
        <p class="font-semibold">All current readiness checks passed.</p>
        <p class="mt-1 text-sm">Inputs can now be converted into a solver snapshot.</p>
      </div>
    </div>
  </SchedulingInputsLayout>
</template>
