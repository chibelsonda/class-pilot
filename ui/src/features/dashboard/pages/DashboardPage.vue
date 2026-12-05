<script setup lang="ts">
import { computed } from 'vue';
import { useQuery } from '@tanstack/vue-query';
import {
  ArrowRight,
  BookOpen,
  CalendarCheck2,
  Check,
  CircleAlert,
  ClipboardCheck,
  DoorOpen,
  Sparkles,
  Users,
  UsersRound,
} from 'lucide-vue-next';
import { RouterLink } from 'vue-router';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import { isBackendDashboardEnabled, isBackendReadinessEnabled } from '@/shared/lib/env';
import { useAuthStore } from '@/features/auth/stores/auth';
import { getReadiness } from '@/features/scheduling-inputs/services/schedulingInputsService';
import { useContextStore } from '@/features/settings/stores/context';
import { getDashboardSummary } from '../services/dashboardService';

const schedulingRoles = new Set([
  'school_administrator',
  'school_scheduler',
  'principal',
  'department_head',
]);

const context = useContextStore();
const auth = useAuthStore();
const schoolUuid = computed(() => context.activeSchoolUuid);
const academicTermUuid = computed(() => context.activeTermUuid);
const schoolName = computed(() => context.activeSchool?.name ?? 'your school');
const academicTermName = computed(
  () => context.activeSchool?.academic_term_name ?? 'No active term selected',
);
const canManageScheduling = computed(() =>
  Boolean(context.activeSchool?.role_codes.some((role) => schedulingRoles.has(role))),
);
const dashboardDataConfigured = isBackendDashboardEnabled;
const readinessDataConfigured = isBackendReadinessEnabled;

const summaryQuery = useQuery({
  queryKey: computed(() => ['dashboard-summary', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading its dashboard.');
    return getDashboardSummary(schoolUuid.value);
  },
  enabled: computed(() => Boolean(dashboardDataConfigured && schoolUuid.value)),
});

const readinessQuery = useQuery({
  queryKey: computed(() => ['scheduling-readiness', schoolUuid.value, academicTermUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value || !academicTermUuid.value) {
      throw new Error('Select an academic term before checking the schedule.');
    }
    return getReadiness(schoolUuid.value, academicTermUuid.value);
  },
  enabled: computed(() =>
    Boolean(
      readinessDataConfigured &&
      schoolUuid.value &&
      academicTermUuid.value &&
      canManageScheduling.value,
    ),
  ),
});

const metrics = computed(() => {
  const summary = summaryQuery.data.value;
  if (!summary) return [];
  return [
    { label: 'Teachers', value: summary.teacher_count, icon: Users, route: 'teachers' },
    { label: 'Subjects', value: summary.subject_count, icon: BookOpen, route: 'subjects' },
    { label: 'Sections', value: summary.section_count, icon: UsersRound, route: 'sections' },
    { label: 'Classrooms', value: summary.room_count, icon: DoorOpen, route: 'rooms' },
  ];
});

const scheduleIssues = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'error').length ?? 0,
);
const scheduleWarnings = computed(
  () => readinessQuery.data.value?.filter((item) => item.severity === 'warning').length ?? 0,
);

const setupSteps = computed(() => {
  const summary = summaryQuery.data.value;
  if (!summary) return [];
  return [
    {
      label: 'Active academic term',
      description: academicTermUuid.value ? academicTermName.value : 'Choose the term to schedule.',
      complete: Boolean(academicTermUuid.value),
      route: 'academic-terms',
    },
    {
      label: 'Teachers',
      description: summary.teacher_count
        ? `${summary.teacher_count} active teacher${summary.teacher_count === 1 ? '' : 's'}`
        : 'Add the teachers who will receive classes.',
      complete: summary.teacher_count > 0,
      route: 'teachers',
    },
    {
      label: 'Subjects',
      description: summary.subject_count
        ? `${summary.subject_count} active subject${summary.subject_count === 1 ? '' : 's'}`
        : 'Add the subjects offered by the school.',
      complete: summary.subject_count > 0,
      route: 'subjects',
    },
    {
      label: 'Sections',
      description: summary.section_count
        ? `${summary.section_count} active section${summary.section_count === 1 ? '' : 's'}`
        : 'Add the classes that need a timetable.',
      complete: summary.section_count > 0,
      route: 'sections',
    },
    {
      label: 'Classrooms',
      description: summary.room_count
        ? `${summary.room_count} available classroom${summary.room_count === 1 ? '' : 's'}`
        : 'Add rooms and their capacities.',
      complete: summary.room_count > 0,
      route: 'rooms',
    },
    {
      label: 'Teaching assignments',
      description: summary.assignment_count
        ? `${summary.assignment_count} assignment${summary.assignment_count === 1 ? '' : 's'} prepared`
        : 'Connect teachers, subjects, and sections.',
      complete: summary.assignment_count > 0,
      route: 'teaching-assignments',
    },
  ];
});

const completedSetupSteps = computed(() => setupSteps.value.filter((step) => step.complete).length);
const setupPercentage = computed(() =>
  setupSteps.value.length
    ? Math.round((completedSetupSteps.value / setupSteps.value.length) * 100)
    : 0,
);

const nextAction = computed(() => {
  const summary = summaryQuery.data.value;
  if (!summary) return null;
  if (!canManageScheduling.value) {
    return {
      eyebrow: 'Your workspace',
      title: 'View your teaching schedule.',
      description: 'Open your personal schedule, availability, and school updates in one place.',
      label: 'Open my schedule',
      route: 'teacher-portal',
      icon: CalendarCheck2,
    };
  }
  if (!academicTermUuid.value) {
    return {
      eyebrow: 'Start here',
      title: 'Select an active academic term.',
      description: 'Schedules and teaching requirements are organized by academic term.',
      label: 'Manage academic terms',
      route: 'academic-terms',
      icon: CalendarCheck2,
    };
  }

  const incompleteStep = setupSteps.value.find((step) => !step.complete);
  if (incompleteStep) {
    return {
      eyebrow: 'Next step',
      title: `Complete ${incompleteStep.label.toLowerCase()}.`,
      description: incompleteStep.description,
      label: `Open ${incompleteStep.label.toLowerCase()}`,
      route: incompleteStep.route,
      icon: ClipboardCheck,
    };
  }
  if (readinessQuery.error.value) {
    return {
      eyebrow: 'Schedule check unavailable',
      title: 'Review your schedule information.',
      description: 'We couldn’t complete the automatic check. Open schedule checks and try again.',
      label: 'Open schedule checks',
      route: 'scheduling-readiness',
      icon: CircleAlert,
    };
  }
  if (scheduleIssues.value > 0) {
    return {
      eyebrow: 'Needs attention',
      title: `Resolve ${scheduleIssues.value} schedule ${scheduleIssues.value === 1 ? 'issue' : 'issues'}.`,
      description: 'Review the highlighted school data before creating the timetable.',
      label: 'Review schedule checks',
      route: 'scheduling-readiness',
      icon: CircleAlert,
    };
  }
  if (summary.schedule_version_count === 0) {
    return {
      eyebrow: 'Ready to schedule',
      title: 'Create your first timetable.',
      description: 'Your core school information is ready for schedule generation.',
      label: 'Create timetable',
      route: 'scheduler',
      icon: Sparkles,
    };
  }
  if (summary.published_schedule_count === 0) {
    return {
      eyebrow: 'Schedule in progress',
      title: 'Review your draft timetable.',
      description: 'Check the latest draft and continue the review and approval process.',
      label: 'Open master timetable',
      route: 'timetable',
      icon: CalendarCheck2,
    };
  }
  return {
    eyebrow: 'Schedule available',
    title: 'Your published timetable is ready.',
    description: 'View the current school week or continue preparing a future version.',
    label: 'View master timetable',
    route: 'timetable',
    icon: CalendarCheck2,
  };
});
</script>

<template>
  <section aria-labelledby="dashboard-title">
    <div class="flex flex-col justify-between gap-5 md:flex-row md:items-end">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">
          {{ schoolName }}
        </p>
        <h1
          id="dashboard-title"
          class="text-3xl font-bold tracking-tight text-slate-950 dark:text-white sm:text-4xl"
        >
          Welcome back, {{ auth.displayName }}.
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-700 dark:text-slate-300">
          Here’s an overview of your school and the next step for keeping the timetable on track.
        </p>
      </div>
      <RouterLink
        v-if="nextAction"
        :to="{ name: nextAction.route }"
        class="inline-flex items-center justify-center gap-2 self-start rounded-lg bg-brand-600 px-4 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-brand-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500 focus-visible:ring-offset-2 md:self-auto"
      >
        <component :is="nextAction.icon" :size="17" aria-hidden="true" />
        {{ nextAction.label }}
      </RouterLink>
    </div>

    <div
      v-if="!dashboardDataConfigured"
      class="mt-8 flex gap-3 rounded-xl border border-amber-300 bg-amber-50 p-4 text-amber-950 dark:border-amber-800 dark:bg-amber-950 dark:text-amber-100"
      role="status"
    >
      <CircleAlert class="mt-0.5 shrink-0" :size="19" aria-hidden="true" />
      <div>
        <p class="text-sm font-semibold">School information is unavailable</p>
        <p class="mt-1 text-sm leading-6 text-amber-900 dark:text-amber-200">
          Refresh the page or contact your school administrator if this continues.
        </p>
      </div>
    </div>

    <div
      v-if="summaryQuery.isLoading.value"
      class="mt-8 grid gap-5 lg:grid-cols-[1.15fr_0.85fr]"
      aria-label="Loading school overview"
    >
      <div class="h-80 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />
      <div class="h-80 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />
    </div>

    <div
      v-else-if="summaryQuery.error.value"
      class="mt-8 rounded-xl border border-red-200 bg-red-50 p-5 text-sm text-red-800 dark:border-red-900 dark:bg-red-950 dark:text-red-200"
      role="alert"
    >
      We couldn’t load your school overview. Refresh the page to try again.
    </div>

    <template v-else-if="summaryQuery.data.value">
      <div class="mt-8 grid gap-5 lg:grid-cols-[1.15fr_0.85fr]">
        <section
          class="rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
          aria-labelledby="setup-progress-title"
        >
          <div class="flex flex-wrap items-start justify-between gap-4">
            <div>
              <h2
                id="setup-progress-title"
                class="text-lg font-semibold text-slate-950 dark:text-white"
              >
                School setup
              </h2>
              <p class="mt-1 text-sm text-slate-700 dark:text-slate-300">
                Complete these essentials before building the timetable.
              </p>
            </div>
            <span class="text-sm font-normal text-slate-800 dark:text-slate-200">
              {{ completedSetupSteps }} of {{ setupSteps.length }} complete
            </span>
          </div>

          <div
            class="mt-5 h-2 overflow-hidden rounded-full bg-slate-200 dark:bg-slate-800"
            role="progressbar"
            aria-label="School setup progress"
            :aria-valuenow="setupPercentage"
            aria-valuemin="0"
            aria-valuemax="100"
          >
            <div
              class="h-full rounded-full bg-brand-600 transition-[width] motion-reduce:transition-none"
              :style="{ width: `${setupPercentage}%` }"
            />
          </div>

          <div class="mt-4 divide-y divide-slate-200 dark:divide-slate-800">
            <RouterLink
              v-for="step in setupSteps"
              :key="step.label"
              :to="{ name: step.route }"
              class="group flex items-center gap-3 py-3 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500"
            >
              <span
                class="grid size-8 shrink-0 place-items-center rounded-full"
                :class="
                  step.complete
                    ? 'bg-emerald-100 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300'
                    : 'bg-slate-100 text-slate-600 dark:bg-slate-800 dark:text-slate-300'
                "
              >
                <Check v-if="step.complete" :size="16" aria-hidden="true" />
                <ArrowRight v-else :size="16" aria-hidden="true" />
              </span>
              <span class="min-w-0 flex-1">
                <span class="block text-sm font-medium text-slate-950 dark:text-white">
                  {{ step.label }}
                </span>
                <span class="mt-0.5 block text-sm text-slate-700 dark:text-slate-300">
                  {{ step.description }}
                </span>
              </span>
              <StatusBadge :tone="step.complete ? 'success' : 'neutral'">
                {{ step.complete ? 'Complete' : 'To do' }}
              </StatusBadge>
            </RouterLink>
          </div>
        </section>

        <section
          v-if="nextAction"
          class="flex flex-col rounded-2xl bg-brand-950 p-6 text-white shadow-panel dark:bg-brand-900"
          aria-labelledby="next-action-title"
        >
          <span class="grid size-11 place-items-center rounded-xl bg-white/10 text-brand-200">
            <component :is="nextAction.icon" :size="22" aria-hidden="true" />
          </span>
          <p class="mt-6 text-sm font-normal text-brand-200">{{ nextAction.eyebrow }}</p>
          <h2 id="next-action-title" class="mt-2 text-2xl font-semibold leading-tight">
            {{ nextAction.title }}
          </h2>
          <p class="mt-3 text-sm leading-6 text-brand-100">
            {{ nextAction.description }}
          </p>
          <RouterLink
            :to="{ name: nextAction.route }"
            class="mt-auto inline-flex w-fit items-center gap-2 pt-8 text-sm font-semibold text-white underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-white"
          >
            {{ nextAction.label }} <ArrowRight :size="16" aria-hidden="true" />
          </RouterLink>

          <dl
            v-if="canManageScheduling"
            class="mt-8 grid grid-cols-2 gap-3 border-t border-white/15 pt-5"
          >
            <div>
              <dt class="text-xs text-brand-200">Active term</dt>
              <dd class="mt-1 text-sm font-medium">{{ academicTermName }}</dd>
            </div>
            <div>
              <dt class="text-xs text-brand-200">Schedule checks</dt>
              <dd class="mt-1 text-sm font-medium">
                <span v-if="readinessQuery.isLoading.value">Checking…</span>
                <span v-else-if="readinessQuery.error.value">Unavailable</span>
                <span v-else-if="scheduleIssues">{{ scheduleIssues }} to fix</span>
                <span v-else-if="scheduleWarnings">{{ scheduleWarnings }} recommendations</span>
                <span v-else>All clear</span>
              </dd>
            </div>
          </dl>
        </section>
      </div>

      <div class="mt-5 grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <RouterLink
          v-for="metric in metrics"
          :key="metric.label"
          :to="{ name: metric.route }"
          class="rounded-2xl border border-slate-200 bg-white p-5 shadow-panel transition hover:-translate-y-0.5 hover:border-brand-300 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500 motion-reduce:transform-none dark:border-slate-800 dark:bg-slate-900"
        >
          <div class="flex items-start justify-between">
            <component
              :is="metric.icon"
              :size="20"
              class="text-brand-700 dark:text-brand-300"
              aria-hidden="true"
            />
            <span class="text-3xl font-bold text-slate-950 dark:text-white">{{
              metric.value
            }}</span>
          </div>
          <p class="mt-4 text-sm font-normal text-slate-700 dark:text-slate-300">
            {{ metric.label }}
          </p>
        </RouterLink>
      </div>
    </template>
  </section>
</template>
