<script setup lang="ts">
import { computed, ref } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { Download, FileCheck2, FileUp, History } from 'lucide-vue-next';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useToast } from '@/shared/composables/useToast';
import { useContextStore } from '@/features/settings/stores/context';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import {
  csvFileSchema,
  importSetupSchema,
  importTemplates,
  validateImportRows,
  type ImportResourceType,
  type ImportValidationError,
} from '../schemas/import';
import { csvCell, downloadCsv, parseCsv, type ParsedCsv } from '../services/csv';
import {
  getImportErrors,
  importSchoolData,
  listImportJobs,
  type ImportErrorDto,
} from '../services/importsService';

const context = useContextStore();
const queryClient = useQueryClient();
const toast = useToast();
const drawerOpen = ref(false);
const selectedFile = ref<File | null>(null);
const parsed = ref<ParsedCsv | null>(null);
const fileError = ref<string | null>(null);
const validationErrors = ref<ImportValidationError[]>([]);
const serverErrors = ref<ImportErrorDto[]>([]);
const submissionError = ref<string | null>(null);
const schoolUuid = computed(() => context.activeSchoolUuid);
const schoolYearUuid = computed(() => context.activeSchoolYearUuid);
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canManage = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);

const labels: Record<ImportResourceType, string> = {
  departments: 'Departments',
  subjects: 'Subjects',
  sections: 'Sections',
  rooms: 'Classrooms',
  teachers: 'Teachers',
};
const importColumns = [
  { key: 'file', label: 'File' },
  { key: 'type', label: 'Type' },
  { key: 'status', label: 'Status' },
  { key: 'rows', label: 'Rows' },
  { key: 'created', label: 'Created' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;

const jobsQuery = useQuery({
  queryKey: computed(() => ['import-jobs', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading import history.');
    return listImportJobs(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(importSetupSchema),
  initialValues: { resource_type: 'departments' as ImportResourceType },
});
const [resourceType] = defineField('resource_type');

function resetFile(): void {
  selectedFile.value = null;
  parsed.value = null;
  fileError.value = null;
  validationErrors.value = [];
  serverErrors.value = [];
}

function openImport(): void {
  resetForm({ values: { resource_type: 'departments' } });
  resetFile();
  submissionError.value = null;
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  resetFile();
  submissionError.value = null;
}

async function selectFile(event: Event): Promise<void> {
  resetFile();
  const file = (event.target as HTMLInputElement).files?.[0] ?? null;
  if (!file) return;
  const fileResult = csvFileSchema.safeParse(file);
  if (!fileResult.success) {
    fileError.value = fileResult.error.issues[0]?.message ?? 'Choose a valid CSV file.';
    return;
  }
  try {
    const result = parseCsv(await file.text());
    if (result.rows.length > 2000) throw new Error('CSV imports are limited to 2,000 rows.');
    selectedFile.value = file;
    parsed.value = result;
    validationErrors.value = validateImportRows(resourceType.value, result.rows);
  } catch (error) {
    fileError.value = error instanceof Error ? error.message : 'The CSV could not be parsed.';
  }
}

function revalidate(): void {
  serverErrors.value = [];
  if (parsed.value)
    validationErrors.value = validateImportRows(resourceType.value, parsed.value.rows);
}

const submitImport = handleSubmit(async (values) => {
  if (!schoolUuid.value || !selectedFile.value || !parsed.value) {
    fileError.value = 'Choose and validate a CSV file first.';
    return;
  }
  revalidate();
  if (validationErrors.value.length) return;
  submissionError.value = null;
  try {
    const result = await importSchoolData({
      schoolUuid: schoolUuid.value,
      schoolYearUuid: schoolYearUuid.value,
      resourceType: values.resource_type,
      fileName: selectedFile.value.name,
      rows: parsed.value.rows,
    });
    await queryClient.invalidateQueries({ queryKey: ['import-jobs', schoolUuid.value] });
    if (result.status === 'failed') {
      serverErrors.value = result.errors;
      submissionError.value = 'Nothing was imported. Correct the reported rows and try again.';
      return;
    }
    toast.success(
      `${result.imported_count} ${labels[values.resource_type].toLowerCase()} imported successfully.`,
    );
    closeDrawer();
    void queryClient.invalidateQueries({ queryKey: ['academic-resources'] });
    void queryClient.invalidateQueries({ queryKey: ['teachers'] });
    void queryClient.invalidateQueries({ queryKey: ['departments'] });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The import could not be completed.';
  }
});

function downloadTemplate(type = resourceType.value): void {
  downloadCsv(`${type}-template.csv`, `${importTemplates[type]}\n`);
}

function errorReportContent(items: Array<ImportValidationError | ImportErrorDto>): string {
  const lines = ['row_number,field_name,message,row_data'];
  for (const item of items) {
    lines.push(
      [item.row_number, item.field_name ?? '', item.message, JSON.stringify(item.row_data)]
        .map(csvCell)
        .join(','),
    );
  }
  return `${lines.join('\n')}\n`;
}

function downloadCurrentErrors(): void {
  const items = serverErrors.value.length ? serverErrors.value : validationErrors.value;
  downloadCsv(`${resourceType.value}-import-errors.csv`, errorReportContent(items));
}

async function downloadJobErrors(jobUuid: string, type: ImportResourceType): Promise<void> {
  if (!schoolUuid.value) return;
  try {
    const items = await getImportErrors(schoolUuid.value, jobUuid);
    downloadCsv(`${type}-import-errors.csv`, errorReportContent(items));
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Could not download errors.';
  }
}

const activeErrors = computed(() =>
  serverErrors.value.length ? serverErrors.value : validationErrors.value,
);
</script>

<template>
  <section aria-labelledby="imports-title">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Administration</p>
        <h1
          id="imports-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Data imports
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Preview and validate school data before applying every row in one authorized database
          transaction.
        </p>
      </div>
      <BaseButton v-if="canManage" @click="openImport"
        ><FileUp :size="17" /> New CSV import</BaseButton
      >
    </div>

    <AppAlert v-if="jobsQuery.error.value" tone="danger" class="mt-6">{{
      jobsQuery.error.value.message
    }}</AppAlert>
    <AppAlert v-if="submissionError && !drawerOpen" tone="danger" class="mt-6">{{
      submissionError
    }}</AppAlert>

    <div
      class="mt-8 overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-panel dark:border-slate-800 dark:bg-slate-900"
    >
      <div
        class="flex items-center gap-3 border-b border-slate-200 px-5 py-4 dark:border-slate-800"
      >
        <History :size="19" class="text-slate-400" />
        <h2 class="font-extrabold text-slate-950 dark:text-white">Import history</h2>
      </div>
      <div v-if="jobsQuery.isLoading.value" class="p-8 text-sm text-slate-500">
        Loading import history…
      </div>
      <DataTable
        v-else-if="jobsQuery.data.value?.length"
        caption="Import history"
        :columns="importColumns"
        embedded
      >
        <tr v-for="job in jobsQuery.data.value" :key="job.uuid">
          <td class="px-5 py-4 font-semibold text-slate-900 dark:text-white">
            {{ job.file_name }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ labels[job.resource_type] }}
          </td>
          <td class="px-5 py-4">
            <StatusBadge
              :tone="
                job.status === 'completed'
                  ? 'success'
                  : job.status === 'failed'
                    ? 'danger'
                    : 'warning'
              "
              >{{ job.status }}</StatusBadge
            >
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ job.imported_count }}/{{ job.row_count }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ new Date(job.created_at).toLocaleString() }}
          </td>
          <td class="px-5 py-4 text-right">
            <TableActionMenu v-if="job.error_count" :label="`Actions for ${job.file_name}`">
              <TableActionMenuItem
                label="Download errors"
                :icon="Download"
                @select="downloadJobErrors(job.uuid, job.resource_type)"
              />
            </TableActionMenu>
            <span v-else aria-label="No actions available" class="text-slate-400">—</span>
          </td>
        </tr>
      </DataTable>
      <EmptyState
        v-else
        title="No imports yet"
        description="Use a CSV template to add or update school records safely."
      />
    </div>

    <FormDrawer
      :open="drawerOpen"
      title="Import school data"
      description="Rows are validated before any records are changed."
      :close-disabled="isSubmitting"
      @close="closeDrawer"
    >
      <form id="import-form" class="space-y-6" @submit="submitImport">
        <AppAlert v-if="submissionError" tone="danger">{{ submissionError }}</AppAlert>
        <label class="block"
          ><span class="form-label">Data type</span
          ><select
            v-model="resourceType"
            class="form-input"
            :aria-invalid="Boolean(errors.resource_type)"
            @change="revalidate"
          >
            <option v-for="(label, value) in labels" :key="value" :value="value">
              {{ label }}
            </option></select
          ><span v-if="errors.resource_type" class="form-error">{{
            errors.resource_type
          }}</span></label
        >
        <div class="rounded-xl border border-slate-200 p-4 dark:border-slate-800">
          <div class="flex items-center justify-between gap-3">
            <div>
              <p class="text-sm font-bold text-slate-900 dark:text-white">CSV template</p>
              <p class="mt-1 text-xs text-slate-500">
                Start with the expected headers and an example row.
              </p>
            </div>
            <BaseButton size="sm" variant="secondary" @click="downloadTemplate()"
              ><Download :size="15" /> Template</BaseButton
            >
          </div>
        </div>
        <label class="block"
          ><span class="form-label">CSV file</span
          ><input
            type="file"
            accept=".csv,text/csv"
            class="form-input file:mr-3 file:rounded-md file:border-0 file:bg-slate-100 file:px-3 file:py-1.5 file:text-xs file:font-bold dark:file:bg-slate-800 dark:file:text-slate-200"
            :aria-invalid="Boolean(fileError)"
            @change="selectFile"
          /><span v-if="fileError" class="form-error">{{ fileError }}</span></label
        >

        <div v-if="parsed" class="space-y-4">
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-2 text-sm font-bold text-slate-900 dark:text-white">
              <FileCheck2 :size="18" class="text-brand-700 dark:text-brand-300" />
              {{ parsed.rows.length }} rows parsed
            </div>
            <StatusBadge :tone="activeErrors.length ? 'danger' : 'success'">{{
              activeErrors.length ? `${activeErrors.length} errors` : 'Ready'
            }}</StatusBadge>
          </div>
          <div class="overflow-x-auto rounded-xl border border-slate-200 dark:border-slate-800">
            <table class="min-w-full text-left text-xs">
              <thead class="bg-slate-50 dark:bg-slate-950">
                <tr>
                  <th
                    v-for="header in parsed.headers.slice(0, 6)"
                    :key="header"
                    class="px-3 py-2 font-bold text-slate-500"
                  >
                    {{ header }}
                  </th>
                </tr>
              </thead>
              <tbody class="divide-y divide-slate-100 dark:divide-slate-800">
                <tr v-for="(row, index) in parsed.rows.slice(0, 8)" :key="index">
                  <td
                    v-for="header in parsed.headers.slice(0, 6)"
                    :key="header"
                    class="max-w-40 truncate px-3 py-2 text-slate-700 dark:text-slate-200"
                  >
                    {{ row[header] }}
                  </td>
                </tr>
              </tbody>
            </table>
          </div>
          <div
            v-if="activeErrors.length"
            class="rounded-xl border border-red-200 bg-red-50 p-4 dark:border-red-900 dark:bg-red-950/30"
          >
            <div class="flex items-center justify-between gap-3">
              <p class="text-sm font-bold text-red-900 dark:text-red-200">
                Correct these rows before importing
              </p>
              <BaseButton size="sm" variant="secondary" @click="downloadCurrentErrors"
                ><Download :size="15" /> Error report</BaseButton
              >
            </div>
            <ul
              class="mt-3 max-h-40 space-y-2 overflow-y-auto text-xs text-red-800 dark:text-red-300"
            >
              <li
                v-for="(error, index) in activeErrors.slice(0, 20)"
                :key="`${error.row_number}-${error.field_name}-${index}`"
              >
                Row {{ error.row_number
                }}<span v-if="error.field_name">, {{ error.field_name }}</span
                >: {{ error.message }}
              </li>
            </ul>
          </div>
        </div>
      </form>
      <template #footer
        ><div class="form-drawer-actions">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="closeDrawer"
            >Cancel</BaseButton
          ><BaseButton
            type="submit"
            form="import-form"
            :disabled="isSubmitting || !parsed || activeErrors.length > 0"
            >{{ isSubmitting ? 'Importing…' : 'Apply import' }}</BaseButton
          >
        </div></template
      >
    </FormDrawer>
  </section>
</template>
