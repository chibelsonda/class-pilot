<script setup lang="ts">
import DataTablePagination from './DataTablePagination.vue';

interface DataTableColumn {
  key: string;
  label: string;
  headerClass?: string;
}

withDefaults(
  defineProps<{
    caption: string;
    columns: readonly DataTableColumn[];
    totalLabel?: string;
    page?: number;
    totalPages?: number;
    embedded?: boolean;
  }>(),
  {
    totalLabel: undefined,
    page: 1,
    totalPages: 1,
    embedded: false,
  },
);

const emit = defineEmits<{
  previous: [];
  next: [];
}>();
</script>

<template>
  <div
    :class="
      embedded
        ? 'overflow-hidden'
        : 'overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-panel dark:border-slate-800 dark:bg-slate-900'
    "
  >
    <div v-if="$slots.header" class="border-b border-slate-200 dark:border-slate-800">
      <slot name="header" />
    </div>
    <div class="overflow-x-auto">
      <table class="w-full text-left text-sm">
        <caption class="sr-only">
          {{
            caption
          }}
        </caption>
        <thead
          class="bg-slate-50 text-xs font-medium uppercase tracking-wide text-slate-600 dark:bg-slate-950 dark:text-slate-300"
        >
          <tr>
            <th
              v-for="column in columns"
              :key="column.key"
              scope="col"
              :class="['px-5 py-3', column.headerClass]"
            >
              {{ column.label }}
            </th>
          </tr>
        </thead>
        <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
          <slot />
        </tbody>
      </table>
    </div>
    <DataTablePagination
      v-if="totalLabel !== undefined"
      :total-label="totalLabel"
      :page="page"
      :total-pages="totalPages"
      @previous="emit('previous')"
      @next="emit('next')"
    />
  </div>
</template>
