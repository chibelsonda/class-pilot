<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { Archive, CalendarCheck2, CircleAlert, Pencil, Plus } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import { useToast } from '@/shared/composables/useToast';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useContextStore } from '@/features/settings/stores/context';
import { getAcademicCalendarDefaults, getReviewedCalendarSetup } from '../lib/calendarDefaults';
import { periodFormSchema, type PeriodFormValues, type PeriodKind } from '../schemas/period';
import {
  applyDepedCalendarSetup,
  archivePeriod,
  isAcademicTerm,
  listPeriods,
  savePeriod,
  type PeriodDto,
} from '../services/periodsService';

const props = defineProps<{ kind: PeriodKind }>();
const context = useContextStore();
const queryClient = useQueryClient();
const drawerOpen = ref(false);
const editing = ref<PeriodDto | null>(null);
const submissionError = ref<string | null>(null);
const toast = useToast();
const { requestConfirmation } = useConfirmationDialog();
const schoolUuid = computed(() => context.activeSchoolUuid);
const schoolYearUuid = computed(() => context.activeSchoolYearUuid);
const roles = computed(() => context.activeSchool?.role_codes ?? []);
const canManage = computed(() =>
  roles.value.some((role) => role === 'school_administrator' || role === 'school_scheduler'),
);
const isTermPage = computed(() => props.kind === 'academic-terms');
const title = computed(() => (isTermPage.value ? 'Academic terms' : 'School years'));
const singular = computed(() => (isTermPage.value ? 'academic term' : 'school year'));
const reviewedCalendarSetup = computed(() =>
  getReviewedCalendarSetup(context.activeSchool?.school_year_name),
);
const periodColumns = computed(() => [
  { key: 'name', label: 'Name' },
  ...(isTermPage.value ? [{ key: 'sequence', label: 'Sequence' }] : []),
  { key: 'dates', label: 'Dates' },
  { key: 'status', label: 'Status' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);

const periodsQuery = useQuery({
  queryKey: computed(() => [
    'academic-periods',
    props.kind,
    schoolUuid.value,
    schoolYearUuid.value,
  ]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading academic periods.');
    return listPeriods(props.kind, schoolUuid.value, schoolYearUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && (!isTermPage.value || schoolYearUuid.value))),
});

function defaults(): PeriodFormValues {
  const calendar = getAcademicCalendarDefaults();
  return {
    kind: props.kind,
    name: isTermPage.value ? calendar.firstTermName : calendar.schoolYearName,
    starts_on: calendar.schoolYearStartsOn,
    ends_on: isTermPage.value ? calendar.firstTermEndsOn : calendar.schoolYearEndsOn,
    sequence: 1,
    is_active: false,
  };
}

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(periodFormSchema),
  initialValues: defaults(),
});
const [name] = defineField('name');
const [startsOn] = defineField('starts_on');
const [endsOn] = defineField('ends_on');
const [sequence] = defineField('sequence');
const [isActive] = defineField('is_active');

function openCreate(): void {
  editing.value = null;
  submissionError.value = null;
  resetForm({ values: defaults() });
  drawerOpen.value = true;
}

function openEdit(period: PeriodDto): void {
  editing.value = period;
  submissionError.value = null;
  resetForm({
    values: {
      kind: props.kind,
      name: period.name,
      starts_on: period.starts_on,
      ends_on: period.ends_on,
      sequence: isAcademicTerm(period) ? period.sequence : 1,
      is_active: period.is_active,
    },
  });
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  editing.value = null;
  submissionError.value = null;
}

const submitPeriod = handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  submissionError.value = null;
  try {
    await savePeriod(schoolUuid.value, schoolYearUuid.value, editing.value?.uuid ?? null, values);
    toast.success(
      `${singular.value[0]?.toUpperCase()}${singular.value.slice(1)} ${editing.value ? 'updated' : 'created'}.`,
    );
    closeDrawer();
    await queryClient.invalidateQueries({ queryKey: ['academic-periods'] });
    await context.loadSchools(schoolUuid.value);
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The academic period could not be saved.';
  }
});

const archiveMutation = useMutation({
  mutationFn: async (period: PeriodDto) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await archivePeriod(props.kind, schoolUuid.value, period.uuid);
    return period;
  },
  onSuccess: async (period) => {
    toast.success(`${period.name} was archived.`);
    await queryClient.invalidateQueries({ queryKey: ['academic-periods'] });
  },
});

const calendarSetupMutation = useMutation({
  mutationFn: async () => {
    const setup = reviewedCalendarSetup.value;
    if (!schoolUuid.value || !schoolYearUuid.value || !setup?.secondTermEndsOn) {
      throw new Error('Select the covered school year before applying its reviewed calendar.');
    }
    return applyDepedCalendarSetup(
      schoolUuid.value,
      schoolYearUuid.value,
      setup.firstTermEndsOn,
      setup.secondTermEndsOn,
    );
  },
  onSuccess: async () => {
    toast.success('DepEd school calendar applied.');
    await queryClient.invalidateQueries({ queryKey: ['academic-periods'] });
    await queryClient.invalidateQueries({ queryKey: ['scheduling-readiness'] });
    if (schoolUuid.value) await context.loadSchools(schoolUuid.value);
  },
});

async function confirmCalendarSetup(): Promise<void> {
  const setup = reviewedCalendarSetup.value;
  if (!setup?.secondTermEndsOn) return;
  const confirmed = await requestConfirmation({
    title: 'Apply the reviewed DepEd calendar?',
    message:
      'This sets SY 2026–2027 to June 8, 2026–April 8, 2027 and configures the three confirmed, non-overlapping terms. Schedules under active review or in an approved, published, or archived state prevent this change.',
    confirmLabel: 'Apply calendar',
  });
  if (confirmed) calendarSetupMutation.mutate();
}

async function confirmArchive(period: PeriodDto): Promise<void> {
  const confirmed = await requestConfirmation({
    title: `Archive ${period.name}?`,
    message: 'Historical schedules will be preserved.',
    confirmLabel: 'Archive',
    tone: 'danger',
  });
  if (confirmed) archiveMutation.mutate(period);
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat('en-PH', { dateStyle: 'medium', timeZone: 'Asia/Manila' }).format(
    new Date(`${value}T00:00:00+08:00`),
  );
}

watch(
  () => [props.kind, schoolUuid.value],
  () => closeDrawer(),
);
</script>

<template>
  <section :aria-labelledby="`${kind}-title`">
    <div class="flex flex-col gap-5 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">School management</p>
        <h1
          :id="`${kind}-title`"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          {{ title }}
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          {{
            isTermPage
              ? `Configure terms inside ${context.activeSchool?.school_year_name ?? 'the active school year'}.`
              : 'Maintain active and historical school-year calendars without overwriting schedules.'
          }}
        </p>
      </div>
      <div v-if="canManage" class="flex flex-wrap items-center gap-3">
        <BaseButton
          v-if="reviewedCalendarSetup"
          data-test="apply-deped-calendar"
          variant="secondary"
          :disabled="calendarSetupMutation.isPending.value"
          @click="confirmCalendarSetup"
        >
          <CalendarCheck2 :size="17" />
          {{ calendarSetupMutation.isPending.value ? 'Applying…' : 'Apply DepEd calendar' }}
        </BaseButton>
        <BaseButton @click="openCreate"><Plus :size="17" />Add {{ singular }}</BaseButton>
      </div>
    </div>

    <AppAlert v-if="archiveMutation.error.value" tone="danger" class="mt-6">
      {{ archiveMutation.error.value.message }}
    </AppAlert>
    <AppAlert v-if="calendarSetupMutation.error.value" tone="danger" class="mt-6">
      {{ calendarSetupMutation.error.value.message }}
    </AppAlert>

    <div class="mt-8">
      <div
        v-if="periodsQuery.isLoading.value"
        class="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
      >
        Loading {{ title.toLowerCase() }}…
      </div>
      <AppAlert v-else-if="periodsQuery.error.value" tone="danger">
        {{ periodsQuery.error.value.message }}
      </AppAlert>
      <DataTable
        v-else-if="periodsQuery.data.value?.length"
        :caption="title"
        :columns="periodColumns"
        :total-label="`${periodsQuery.data.value.length} ${singular}${periodsQuery.data.value.length === 1 ? '' : 's'}`"
      >
        <tr v-for="period in periodsQuery.data.value" :key="period.uuid">
          <td class="px-5 py-4 font-semibold text-slate-900 dark:text-white">
            {{ period.name }}
          </td>
          <td v-if="isTermPage" class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ isAcademicTerm(period) ? `Term ${period.sequence}` : '—' }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ formatDate(period.starts_on) }} – {{ formatDate(period.ends_on) }}
          </td>
          <td class="px-5 py-4">
            <StatusBadge :tone="period.is_active ? 'success' : 'neutral'">
              {{ period.is_active ? 'Active' : 'Inactive' }}
            </StatusBadge>
          </td>
          <td v-if="canManage" class="px-5 py-4 text-right">
            <TableActionMenu :label="`Actions for ${period.name}`">
              <TableActionMenuItem label="Edit" :icon="Pencil" @select="openEdit(period)" />
              <TableActionMenuItem
                v-if="!period.is_active"
                label="Archive"
                :icon="Archive"
                tone="danger"
                @select="confirmArchive(period)"
              />
            </TableActionMenu>
          </td>
        </tr>
      </DataTable>
      <EmptyState
        v-else
        :title="`No ${title.toLowerCase()} found`"
        :description="`Add the first ${singular} to continue school configuration.`"
      />
    </div>

    <FormDrawer
      :open="drawerOpen"
      :title="`${editing ? 'Edit' : 'Add'} ${singular}`"
      description="Date changes are validated before they are saved. Historical schedule records are preserved."
      :close-disabled="isSubmitting"
      @close="closeDrawer"
    >
      <form class="space-y-5" @submit="submitPeriod">
        <label class="block">
          <span class="form-label">Name</span>
          <input v-model="name" class="form-input" :aria-invalid="Boolean(errors.name)" />
          <span v-if="errors.name" class="form-error">{{ errors.name }}</span>
        </label>
        <label v-if="isTermPage" class="block">
          <span class="form-label">Sequence</span>
          <input
            v-model="sequence"
            type="number"
            min="1"
            max="20"
            class="form-input"
            :aria-invalid="Boolean(errors.sequence)"
          />
          <span v-if="errors.sequence" class="form-error">{{ errors.sequence }}</span>
        </label>
        <div class="grid gap-4 sm:grid-cols-2">
          <label class="block">
            <span class="form-label">Starts on</span>
            <input
              v-model="startsOn"
              type="date"
              class="form-input"
              :aria-invalid="Boolean(errors.starts_on)"
            />
            <span v-if="errors.starts_on" class="form-error">{{ errors.starts_on }}</span>
          </label>
          <label class="block">
            <span class="form-label">Ends on</span>
            <input
              v-model="endsOn"
              type="date"
              class="form-input"
              :aria-invalid="Boolean(errors.ends_on)"
            />
            <span v-if="errors.ends_on" class="form-error">{{ errors.ends_on }}</span>
          </label>
        </div>
        <label class="form-checkbox-row">
          <input
            v-model="isActive"
            type="checkbox"
            class="mt-1 size-4 rounded border-slate-300 text-brand-700 focus:ring-brand-600"
          />
          <span
            ><span class="block text-sm font-normal text-slate-900 dark:text-white"
              >Make active</span
            ><span class="mt-1 block text-sm text-slate-500"
              >Activating this record deactivates the current one in the same scope.</span
            ></span
          >
        </label>
        <div
          v-if="submissionError"
          class="flex gap-2 rounded-lg bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          <CircleAlert :size="17" class="shrink-0" />{{ submissionError }}
        </div>
        <div class="form-drawer-actions pt-4">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="closeDrawer"
            >Cancel</BaseButton
          >
          <BaseButton type="submit" :disabled="isSubmitting">{{
            isSubmitting ? (editing ? 'Updating…' : 'Saving…') : editing ? 'Update' : 'Save'
          }}</BaseButton>
        </div>
      </form>
    </FormDrawer>
  </section>
</template>
