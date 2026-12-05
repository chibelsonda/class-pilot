<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useQuery } from '@tanstack/vue-query';
import { useRoute, useRouter } from 'vue-router';
import { FileSpreadsheet, Printer } from 'lucide-vue-next';
import {
  getScheduleEntries,
  listScheduleVersions,
} from '@/features/scheduler/services/scheduleService';
import { listAllSubjects } from '@/features/subjects/services/subjectsApi';
import { useContextStore } from '@/features/settings/stores/context';
import { useTeacherPhotoUrls } from '@/features/teachers/composables/useTeacherPhotoUrls';
import ScheduleDensityToggle from '@/features/timetable/components/ScheduleDensityToggle.vue';
import TimetableTimelineGrid from '@/features/timetable/components/TimetableTimelineGrid.vue';
import { useScheduleDensity } from '@/features/timetable/composables/useScheduleDensity';
import {
  buildScheduleExcelXml,
  downloadReportFile,
  printSchedule,
} from '@/features/timetable/services/reporting';
import { listConfiguredTermTimeSlots } from '@/features/timetable/services/timetableTimeSlots';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import { uuidSchema } from '@/shared/schemas/identifiers';
import {
  filterScheduleEntries,
  parseScheduleViewKind,
  scheduleViewKinds,
  summarizeScheduleEntries,
  type ScheduleViewKind,
} from '../lib/scheduleViews';
import { listScheduleViewOptions } from '../services/scheduleViewOptions';

const context = useContextStore();
const route = useRoute();
const router = useRouter();
const schoolUuid = computed(() => context.activeSchoolUuid);
const schoolYearUuid = computed(() => context.activeSchoolYearUuid);
const termUuid = computed(() => context.activeTermUuid);
const { teacherPhotoUrlFor } = useTeacherPhotoUrls(schoolUuid);
const { density: scheduleDensity } = useScheduleDensity();

function queryString(value: unknown): string {
  return typeof value === 'string' ? value : '';
}

function queryUuid(value: unknown): string {
  const result = uuidSchema.safeParse(queryString(value));
  return result.success ? result.data : '';
}

const selectedKind = ref<ScheduleViewKind>(parseScheduleViewKind(queryString(route.query.view)));
const selectedResourceUuid = ref(queryUuid(route.query.resource));
const selectedVersionUuid = ref(queryUuid(route.query.version));
const reportError = ref<string | null>(null);

const kindCopy: Record<
  ScheduleViewKind,
  { label: string; plural: string; emptyTitle: string; emptyDescription: string }
> = {
  teacher: {
    label: 'Teacher',
    plural: 'Teachers',
    emptyTitle: 'No teachers available',
    emptyDescription: 'Add an active teacher before opening an individual teaching program.',
  },
  section: {
    label: 'Section',
    plural: 'Sections',
    emptyTitle: 'No sections available',
    emptyDescription: 'Add an active section for the selected school year first.',
  },
  room: {
    label: 'Room',
    plural: 'Rooms',
    emptyTitle: 'No rooms available',
    emptyDescription: 'Add an active classroom before opening a room schedule.',
  },
};

const days = [
  { value: 1, label: 'Monday' },
  { value: 2, label: 'Tuesday' },
  { value: 3, label: 'Wednesday' },
  { value: 4, label: 'Thursday' },
  { value: 5, label: 'Friday' },
  { value: 6, label: 'Saturday' },
];

const versionsQuery = useQuery({
  queryKey: computed(() => ['schedule-view-versions', schoolUuid.value, termUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !termUuid.value)
      throw new Error('Select an active school and academic term first.');
    return listScheduleVersions(schoolUuid.value, termUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});

const optionsQuery = useQuery({
  queryKey: computed(() => [
    'schedule-view-options',
    selectedKind.value,
    schoolUuid.value,
    schoolYearUuid.value,
  ]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select an active school first.');
    return listScheduleViewOptions(selectedKind.value, schoolUuid.value, schoolYearUuid.value);
  },
  enabled: computed(() =>
    Boolean(schoolUuid.value && (selectedKind.value !== 'section' || schoolYearUuid.value)),
  ),
});

const entriesQuery = useQuery({
  queryKey: computed(() => ['schedule-view-entries', schoolUuid.value, selectedVersionUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !selectedVersionUuid.value)
      throw new Error('Select a schedule version first.');
    return getScheduleEntries(schoolUuid.value, selectedVersionUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && selectedVersionUuid.value)),
});

const subjectsQuery = useQuery({
  queryKey: computed(() => ['subject-records', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select an active school first.');
    return listAllSubjects(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const configuredTimeSlotsQuery = useQuery({
  queryKey: computed(() => ['timetable-time-slots', schoolUuid.value, termUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !termUuid.value)
      throw new Error('Select an active school and academic term first.');
    return listConfiguredTermTimeSlots(schoolUuid.value, termUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value && termUuid.value)),
});

const selectedVersion = computed(() =>
  versionsQuery.data.value?.find((version) => version.version_uuid === selectedVersionUuid.value),
);
const selectedOption = computed(() =>
  optionsQuery.data.value?.find((option) => option.uuid === selectedResourceUuid.value),
);
const entries = computed(() =>
  filterScheduleEntries(
    entriesQuery.data.value ?? [],
    selectedKind.value,
    selectedResourceUuid.value,
  ),
);
const summary = computed(() => summarizeScheduleEntries(entries.value));
const subjectColorByUuid = computed(
  () => new Map(subjectsQuery.data.value?.map((subject) => [subject.uuid, subject.color]) ?? []),
);
const pageError = computed(
  () =>
    versionsQuery.error.value?.message ??
    optionsQuery.error.value?.message ??
    entriesQuery.error.value?.message ??
    configuredTimeSlotsQuery.error.value?.message ??
    reportError.value,
);

function selectKind(kind: ScheduleViewKind): void {
  if (selectedKind.value === kind) return;
  selectedKind.value = kind;
  selectedResourceUuid.value = '';
  reportError.value = null;
}

function syncRouteQuery(): void {
  const nextQuery = { ...route.query };
  nextQuery.view = selectedKind.value;
  if (selectedResourceUuid.value) nextQuery.resource = selectedResourceUuid.value;
  else delete nextQuery.resource;
  if (selectedVersionUuid.value) nextQuery.version = selectedVersionUuid.value;
  else delete nextQuery.version;

  const currentView = queryString(route.query.view);
  const currentResource = queryString(route.query.resource);
  const currentVersion = queryString(route.query.version);
  if (
    currentView === selectedKind.value &&
    currentResource === selectedResourceUuid.value &&
    currentVersion === selectedVersionUuid.value
  )
    return;
  void router.replace({ query: nextQuery });
}

watch(
  () => versionsQuery.data.value,
  (versions) => {
    if (versions === undefined) return;
    if (!versions?.length) {
      selectedVersionUuid.value = '';
      return;
    }
    if (!versions.some((version) => version.version_uuid === selectedVersionUuid.value)) {
      selectedVersionUuid.value = versions[0]?.version_uuid ?? '';
    }
  },
  { immediate: true },
);

watch(
  () => optionsQuery.data.value,
  (options) => {
    if (options === undefined) return;
    if (!options?.length) {
      selectedResourceUuid.value = '';
      return;
    }
    if (!options.some((option) => option.uuid === selectedResourceUuid.value)) {
      selectedResourceUuid.value = options[0]?.uuid ?? '';
    }
  },
  { immediate: true },
);

watch([selectedKind, selectedResourceUuid, selectedVersionUuid], syncRouteQuery);

const reportContext = computed(() => ({
  schoolName: `${context.activeSchool?.name ?? 'School'} — ${selectedOption.value?.label ?? kindCopy[selectedKind.value].label}`,
  termName: context.activeSchool?.academic_term_name ?? 'Academic term',
  versionLabel: selectedVersion.value
    ? `Version ${selectedVersion.value.version_number}`
    : 'Schedule version',
}));

function reportFileStem(): string {
  const value = `${context.activeSchool?.name ?? 'school'}-${selectedKind.value}-${selectedOption.value?.label ?? 'schedule'}-v${selectedVersion.value?.version_number ?? 'current'}`;
  return (
    value
      .toLowerCase()
      .replace(/[^a-z0-9]+/g, '-')
      .replace(/^-|-$/g, '') || 'schedule-view'
  );
}

function exportExcel(): void {
  reportError.value = null;
  try {
    const school = context.activeSchool;
    const version = selectedVersion.value;
    downloadReportFile(
      `${reportFileStem()}.xls`,
      buildScheduleExcelXml(entries.value, {
        schoolName: school?.name ?? 'School',
        schoolCode: school?.school_code,
        schoolYearName: school?.school_year_name,
        termName: school?.academic_term_name ?? 'Academic term',
        versionLabel: version ? `Version ${version.version_number}` : 'Schedule version',
        versionStatus: version?.status,
        revision: version?.revision,
        viewLabel: kindCopy[selectedKind.value].label,
        resourceName: selectedOption.value?.label ?? 'Schedule',
        resourceDetail: selectedOption.value?.detail,
        generatedAt: new Intl.DateTimeFormat('en-PH', {
          dateStyle: 'medium',
          timeStyle: 'short',
          timeZone: school?.timezone ?? 'Asia/Manila',
        }).format(new Date()),
      }),
      'application/vnd.ms-excel;charset=utf-8',
    );
  } catch (error) {
    reportError.value =
      error instanceof Error ? error.message : 'The Excel workbook could not be generated.';
  }
}

function printView(): void {
  reportError.value = null;
  try {
    printSchedule(entries.value, reportContext.value);
  } catch (error) {
    reportError.value =
      error instanceof Error ? error.message : 'The printable schedule could not be opened.';
  }
}
</script>

<template>
  <section aria-labelledby="schedule-views-title">
    <div class="flex flex-col justify-between gap-5 xl:flex-row xl:items-end">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Weekly views</p>
        <h1
          id="schedule-views-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Schedule views
        </h1>
        <p class="mt-3 max-w-3xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Review a teacher, section, or room against any authorized schedule version. These views
          are read-only and do not change the master timetable.
        </p>
      </div>
      <div class="flex flex-wrap gap-2">
        <ScheduleDensityToggle v-model="scheduleDensity" />
        <BaseButton variant="secondary" :disabled="!entries.length" @click="exportExcel">
          <FileSpreadsheet :size="16" aria-hidden="true" />Export Excel
        </BaseButton>
        <BaseButton variant="secondary" :disabled="!entries.length" @click="printView">
          <Printer :size="16" aria-hidden="true" />Print
        </BaseButton>
      </div>
    </div>

    <AppAlert v-if="pageError" tone="danger" class="mt-6">{{ pageError }}</AppAlert>

    <div
      class="mt-7 rounded-2xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
    >
      <nav
        aria-label="Schedule view type"
        class="flex flex-wrap gap-2 border-b border-slate-200 pb-5 dark:border-slate-800"
      >
        <button
          v-for="kind in scheduleViewKinds"
          :key="kind"
          type="button"
          class="rounded-lg border px-4 py-2 text-sm font-bold transition-colors focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600"
          :class="
            selectedKind === kind
              ? 'border-brand-600 bg-brand-50 text-brand-800 dark:bg-brand-950/50 dark:text-brand-200'
              : 'border-slate-200 text-slate-600 hover:border-slate-300 hover:bg-slate-50 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800'
          "
          :aria-pressed="selectedKind === kind"
          @click="selectKind(kind)"
        >
          {{ kindCopy[kind].plural }}
        </button>
      </nav>

      <div
        class="mt-5 grid gap-4 md:grid-cols-2 xl:grid-cols-[minmax(0,1fr)_minmax(0,1fr)_auto] xl:items-end"
      >
        <label class="block">
          <span class="form-label">Schedule version</span>
          <select
            v-model="selectedVersionUuid"
            class="form-input"
            :disabled="!versionsQuery.data.value?.length"
          >
            <option value="" disabled>Select a schedule version</option>
            <option
              v-for="version in versionsQuery.data.value ?? []"
              :key="version.version_uuid"
              :value="version.version_uuid"
            >
              Version {{ version.version_number }} · {{ version.status.replaceAll('_', ' ') }} ·
              {{ version.entry_count }} meetings
            </option>
          </select>
        </label>
        <label class="block">
          <span class="form-label">{{ kindCopy[selectedKind].label }}</span>
          <select
            v-model="selectedResourceUuid"
            class="form-input"
            :disabled="!optionsQuery.data.value?.length"
          >
            <option value="" disabled>Select a {{ selectedKind }}</option>
            <option
              v-for="option in optionsQuery.data.value ?? []"
              :key="option.uuid"
              :value="option.uuid"
            >
              {{ option.label }} · {{ option.detail }}
            </option>
          </select>
        </label>
        <div v-if="selectedVersion" class="pb-1 xl:text-right">
          <StatusBadge :tone="selectedVersion.status === 'published' ? 'success' : 'neutral'">
            {{ selectedVersion.status.replaceAll('_', ' ') }}
          </StatusBadge>
          <p class="mt-2 text-xs font-normal text-slate-500">
            Version {{ selectedVersion.version_number }} · Revision {{ selectedVersion.revision }}
          </p>
        </div>
      </div>
    </div>

    <div
      v-if="
        versionsQuery.isLoading.value ||
        optionsQuery.isLoading.value ||
        entriesQuery.isLoading.value
      "
      class="mt-7 rounded-2xl border border-slate-200 bg-white p-10 text-center text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
      role="status"
    >
      Loading schedule view…
    </div>

    <EmptyState
      v-else-if="!versionsQuery.data.value?.length"
      class="mt-7"
      title="No schedule versions available"
      description="Generate a draft schedule before opening teacher, section, or room views."
    />

    <EmptyState
      v-else-if="!optionsQuery.data.value?.length"
      class="mt-7"
      :title="kindCopy[selectedKind].emptyTitle"
      :description="kindCopy[selectedKind].emptyDescription"
    />

    <template v-else-if="selectedOption">
      <div class="mt-7 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <article
          class="rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900 sm:col-span-2 xl:col-span-1"
        >
          <p class="text-xs font-normal uppercase tracking-wide text-slate-500">
            {{ kindCopy[selectedKind].label }}
          </p>
          <p class="mt-2 text-lg font-semibold text-slate-950 dark:text-white">
            {{ selectedOption.label }}
          </p>
          <p class="mt-1 text-sm text-slate-500">{{ selectedOption.detail }}</p>
        </article>
        <article
          class="rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <p class="text-xs font-normal uppercase tracking-wide text-slate-500">Meetings</p>
          <p class="mt-2 text-2xl font-semibold text-slate-950 dark:text-white">
            {{ summary.meetingCount }}
          </p>
        </article>
        <article
          class="rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <p class="text-xs font-normal uppercase tracking-wide text-slate-500">Weekly minutes</p>
          <p class="mt-2 text-2xl font-semibold text-slate-950 dark:text-white">
            {{ summary.instructionalMinutes }}
          </p>
        </article>
        <article
          class="rounded-xl border border-slate-200 bg-white p-5 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <p class="text-xs font-normal uppercase tracking-wide text-slate-500">Subjects</p>
          <p class="mt-2 text-2xl font-semibold text-slate-950 dark:text-white">
            {{ summary.subjectCount }}
          </p>
        </article>
      </div>

      <div
        v-if="entries.length"
        class="mt-7"
      >
        <TimetableTimelineGrid
          :entries="entries"
          :days="days"
          :configured-slots="configuredTimeSlotsQuery.data.value ?? []"
          :subject-color-by-uuid="subjectColorByUuid"
          :teacher-photo-url-for="teacherPhotoUrlFor"
          :can-edit="false"
          :compact="scheduleDensity === 'compact'"
          :aria-label="`Weekly ${selectedKind} schedule for ${selectedOption.label}. Scroll to view additional times and days.`"
        />
      </div>

      <EmptyState
        v-else
        class="mt-7"
        :title="`No meetings for ${selectedOption.label}`"
        description="The selected resource has no meetings in this schedule version. Try another version or resource."
      />
    </template>
  </section>
</template>
