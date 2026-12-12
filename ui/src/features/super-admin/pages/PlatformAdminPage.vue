<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { RouterLink, useRouter } from 'vue-router';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  BookOpenCheck,
  Building2,
  CreditCard,
  FileClock,
  LayoutDashboard,
  LogOut,
  Pencil,
  Plus,
  ShieldOff,
  ShieldCheck,
} from 'lucide-vue-next';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useToast } from '@/shared/composables/useToast';
import { suggestSystemCode } from '@/shared/lib/businessCode';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useAuthStore } from '@/features/auth/stores/auth';
import {
  billingReviewSchema,
  curriculumReviewSchema,
  planManagementSchema,
  schoolStatusChangeSchema,
} from '../schemas/platform';
import {
  getPlatformOverview,
  listPlatformAuditLogs,
  listPlatformBillingRequests,
  listPlatformCurriculumReviews,
  listPlatformSchools,
  listPlatformSubscriptionPlans,
  reviewBillingRequest,
  reviewPlatformCurriculumVersion,
  saveSubscriptionPlan,
  updatePlatformSchoolStatus,
  type PlatformBillingDto,
  type PlatformCurriculumReviewDto,
  type PlatformPlanDto,
  type PlatformSchoolDto,
} from '../services/platformService';

type Tab = 'overview' | 'schools' | 'curriculum' | 'billing' | 'plans' | 'audit';
type DrawerMode = 'school-status' | 'curriculum-review' | 'billing-review' | 'plan' | null;

const schoolColumns = [
  { key: 'school', label: 'School' },
  { key: 'subscription', label: 'Subscription' },
  { key: 'usage', label: 'Usage' },
  { key: 'status', label: 'Status' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;
const curriculumColumns = [
  { key: 'curriculum', label: 'Curriculum version' },
  { key: 'school', label: 'School' },
  { key: 'requirements', label: 'Requirements' },
  { key: 'submitted', label: 'Submitted' },
  { key: 'source', label: 'Source' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;
const billingColumns = [
  { key: 'school', label: 'School' },
  { key: 'plan', label: 'Plan' },
  { key: 'interval', label: 'Interval' },
  { key: 'requested', label: 'Requested' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;
const planColumns = [
  { key: 'plan', label: 'Plan' },
  { key: 'monthly', label: 'Monthly price' },
  { key: 'annual', label: 'Annual price' },
  { key: 'limits', label: 'Limits' },
  { key: 'status', label: 'Status' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;
const auditColumns = [
  { key: 'action', label: 'Action' },
  { key: 'school', label: 'School' },
  { key: 'resource', label: 'Resource' },
  { key: 'correlation', label: 'Correlation' },
  { key: 'created', label: 'Created' },
] as const;

const auth = useAuthStore();
const router = useRouter();
const queryClient = useQueryClient();
const toast = useToast();
const activeTab = ref<Tab>('overview');
const drawerMode = ref<DrawerMode>(null);
const selectedSchool = ref<PlatformSchoolDto | null>(null);
const selectedBilling = ref<PlatformBillingDto | null>(null);
const selectedCurriculum = ref<PlatformCurriculumReviewDto | null>(null);
const submissionError = ref<string | null>(null);
const planCodeWasEdited = ref(false);

const overviewQuery = useQuery({ queryKey: ['platform-overview'], queryFn: getPlatformOverview });
const schoolsQuery = useQuery({
  queryKey: ['platform-schools'],
  queryFn: () => listPlatformSchools(),
});
const billingQuery = useQuery({
  queryKey: ['platform-billing'],
  queryFn: listPlatformBillingRequests,
});
const curriculumQuery = useQuery({
  queryKey: ['platform-curriculum-reviews'],
  queryFn: listPlatformCurriculumReviews,
});
const plansQuery = useQuery({
  queryKey: ['platform-plans'],
  queryFn: listPlatformSubscriptionPlans,
});
const auditQuery = useQuery({ queryKey: ['platform-audit'], queryFn: listPlatformAuditLogs });

const billingForm = useForm({
  validationSchema: toTypedSchema(billingReviewSchema),
  initialValues: {
    request_uuid: '',
    decision: 'approved' as const,
    period_ends_at: '',
    grace_days: 7,
    external_reference: '',
    review_notes: '',
  },
});
const [billingDecision] = billingForm.defineField('decision');
const [periodEndsAt] = billingForm.defineField('period_ends_at');
const [graceDays] = billingForm.defineField('grace_days');
const [externalReference] = billingForm.defineField('external_reference');
const [reviewNotes] = billingForm.defineField('review_notes');

const curriculumForm = useForm({
  validationSchema: toTypedSchema(curriculumReviewSchema),
  initialValues: {
    version_uuid: '',
    decision: 'approved' as const,
    review_notes: '',
  },
});
const [curriculumDecision] = curriculumForm.defineField('decision');
const [curriculumReviewNotes] = curriculumForm.defineField('review_notes');

const planForm = useForm({
  validationSchema: toTypedSchema(planManagementSchema),
  initialValues: {
    plan_uuid: null,
    code: '',
    name: '',
    description: '',
    currency: 'PHP',
    monthly_price: 0,
    annual_price: 0,
    trial_days: 0,
    is_active: true,
    max_teachers: 40,
    max_sections: 20,
    max_users: 10,
    max_schedule_versions: 20,
    imports: false,
    reports: true,
    advanced_solver: false,
  },
});
const planFields = {
  code: planForm.defineField('code')[0],
  name: planForm.defineField('name')[0],
  description: planForm.defineField('description')[0],
  currency: planForm.defineField('currency')[0],
  monthly_price: planForm.defineField('monthly_price')[0],
  annual_price: planForm.defineField('annual_price')[0],
  trial_days: planForm.defineField('trial_days')[0],
  is_active: planForm.defineField('is_active')[0],
  max_teachers: planForm.defineField('max_teachers')[0],
  max_sections: planForm.defineField('max_sections')[0],
  max_users: planForm.defineField('max_users')[0],
  max_schedule_versions: planForm.defineField('max_schedule_versions')[0],
  imports: planForm.defineField('imports')[0],
  reports: planForm.defineField('reports')[0],
  advanced_solver: planForm.defineField('advanced_solver')[0],
};

watch(planFields.name, (value) => {
  if (!planForm.values.plan_uuid && !planCodeWasEdited.value) {
    planFields.code.value = suggestSystemCode(value);
  }
});

const tabs: Array<{ id: Tab; label: string; icon: typeof LayoutDashboard }> = [
  { id: 'overview', label: 'Overview', icon: LayoutDashboard },
  { id: 'schools', label: 'Schools', icon: Building2 },
  { id: 'curriculum', label: 'Curriculum reviews', icon: BookOpenCheck },
  { id: 'billing', label: 'Billing queue', icon: CreditCard },
  { id: 'plans', label: 'Plans', icon: ShieldCheck },
  { id: 'audit', label: 'Audit log', icon: FileClock },
];
const queryError = computed(
  () =>
    overviewQuery.error.value ??
    schoolsQuery.error.value ??
    curriculumQuery.error.value ??
    billingQuery.error.value ??
    plansQuery.error.value ??
    auditQuery.error.value,
);
const overviewCards = computed(() => {
  const item = overviewQuery.data.value;
  if (!item) return [];
  return [
    ['Active schools', item.active_school_count],
    ['Suspended schools', item.suspended_school_count],
    ['Trials', item.trialing_subscription_count],
    ['Active subscriptions', item.active_subscription_count],
    ['Read-only schools', item.read_only_subscription_count],
    ['Pending billing', item.pending_billing_request_count],
  ];
});

function closeDrawer(): void {
  drawerMode.value = null;
  submissionError.value = null;
}

function openSchoolStatus(school: PlatformSchoolDto): void {
  selectedSchool.value = school;
  submissionError.value = null;
  drawerMode.value = 'school-status';
}

function openBillingReview(request: PlatformBillingDto): void {
  selectedBilling.value = request;
  const nextYear = new Date();
  nextYear.setFullYear(nextYear.getFullYear() + 1);
  billingForm.resetForm({
    values: {
      request_uuid: request.request_uuid,
      decision: 'approved',
      period_ends_at: nextYear.toISOString().slice(0, 10),
      grace_days: 7,
      external_reference: '',
      review_notes: '',
    },
  });
  submissionError.value = null;
  drawerMode.value = 'billing-review';
}

function openCurriculumReview(review: PlatformCurriculumReviewDto): void {
  selectedCurriculum.value = review;
  curriculumForm.resetForm({
    values: {
      version_uuid: review.version_uuid,
      decision: 'approved',
      review_notes: '',
    },
  });
  submissionError.value = null;
  drawerMode.value = 'curriculum-review';
}

function openPlan(plan?: PlatformPlanDto): void {
  planCodeWasEdited.value = Boolean(plan);
  const entitlement = plan?.entitlements;
  planForm.resetForm({
    values: {
      plan_uuid: plan?.plan_uuid ?? null,
      code: plan?.code ?? '',
      name: plan?.name ?? '',
      description: plan?.description ?? '',
      currency: plan?.currency ?? 'PHP',
      monthly_price: (plan?.monthly_price_minor ?? 0) / 100,
      annual_price: (plan?.annual_price_minor ?? 0) / 100,
      trial_days: plan?.trial_days ?? 0,
      is_active: plan?.is_active ?? true,
      max_teachers: entitlement?.max_teachers?.limit ?? 40,
      max_sections: entitlement?.max_sections?.limit ?? 20,
      max_users: entitlement?.max_users?.limit ?? 10,
      max_schedule_versions: entitlement?.max_schedule_versions?.limit ?? 20,
      imports: entitlement?.imports?.enabled ?? false,
      reports: entitlement?.reports?.enabled ?? true,
      advanced_solver: entitlement?.advanced_solver?.enabled ?? false,
    },
  });
  submissionError.value = null;
  drawerMode.value = 'plan';
}

async function refreshPlatformData(): Promise<void> {
  await Promise.all([
    queryClient.invalidateQueries({ queryKey: ['platform-overview'] }),
    queryClient.invalidateQueries({ queryKey: ['platform-schools'] }),
    queryClient.invalidateQueries({ queryKey: ['platform-billing'] }),
    queryClient.invalidateQueries({ queryKey: ['platform-curriculum-reviews'] }),
    queryClient.invalidateQueries({ queryKey: ['platform-plans'] }),
    queryClient.invalidateQueries({ queryKey: ['platform-audit'] }),
  ]);
}

async function submitSchoolStatus(): Promise<void> {
  if (!selectedSchool.value) return;
  submissionError.value = null;
  try {
    const values = schoolStatusChangeSchema.parse({
      school_uuid: selectedSchool.value.school_uuid,
      status: selectedSchool.value.status === 'active' ? 'suspended' : 'active',
    });
    await updatePlatformSchoolStatus(values);
    await refreshPlatformData();
    toast.success(`${selectedSchool.value.name} is now ${values.status}.`);
    closeDrawer();
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'School status was not changed.';
  }
}

const submitBilling = billingForm.handleSubmit(async (values) => {
  submissionError.value = null;
  try {
    await reviewBillingRequest(values);
    await refreshPlatformData();
    toast.success(`Billing request ${values.decision}.`);
    closeDrawer();
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Billing review failed.';
  }
});

const submitCurriculumReview = curriculumForm.handleSubmit(async (values) => {
  submissionError.value = null;
  try {
    await reviewPlatformCurriculumVersion(values);
    await refreshPlatformData();
    toast.success(`Curriculum version ${values.decision}.`);
    closeDrawer();
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Curriculum review failed.';
  }
});

const submitPlan = planForm.handleSubmit(async (values) => {
  submissionError.value = null;
  try {
    await saveSubscriptionPlan(values);
    await refreshPlatformData();
    toast.success('Subscription plan saved.');
    closeDrawer();
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Plan could not be saved.';
  }
});

async function signOut(): Promise<void> {
  await auth.signOut();
  queryClient.clear();
  await router.replace({ name: 'auth' });
}

function formatDate(value: string | null): string {
  if (!value) return 'Not set';
  return new Intl.DateTimeFormat('en-PH', { dateStyle: 'medium' }).format(new Date(value));
}
</script>

<template>
  <div class="min-h-screen bg-slate-50 dark:bg-slate-950">
    <header class="border-b border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900">
      <div class="mx-auto flex max-w-[1920px] items-center justify-between px-5 py-4 sm:px-8">
        <div class="flex items-center gap-3">
          <span
            class="grid size-10 place-items-center rounded-xl bg-slate-950 text-white dark:bg-brand-700"
          >
            <ShieldCheck :size="21" />
          </span>
          <div>
            <p class="font-extrabold text-slate-950 dark:text-white">ClassPilot Platform</p>
            <p class="text-xs text-slate-500">Restricted administration</p>
          </div>
        </div>
        <div class="flex gap-2">
          <RouterLink :to="{ name: 'dashboard' }" class="btn-secondary"
            >School workspace</RouterLink
          >
          <BaseButton variant="secondary" @click="signOut"
            ><LogOut :size="16" /> Sign out</BaseButton
          >
        </div>
      </div>
    </header>

    <main class="mx-auto w-full max-w-[1920px] px-5 py-8 sm:px-8">
      <p class="text-sm font-normal text-brand-700 dark:text-brand-400">Platform operations</p>
      <h1 class="mt-2 text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white">
        Administration console
      </h1>
      <p class="mt-3 max-w-3xl text-slate-600 dark:text-slate-400">
        Manage tenant availability, configurable plans, manual billing reviews, and append-only
        platform audit events.
      </p>

      <AppAlert v-if="queryError" tone="danger" class="mt-6">{{ queryError.message }}</AppAlert>
      <AppAlert v-if="submissionError && !drawerMode" tone="danger" class="mt-6">{{
        submissionError
      }}</AppAlert>

      <div
        class="mt-7 flex flex-wrap gap-2 border-b border-slate-200 pb-3 dark:border-slate-800"
        role="tablist"
      >
        <button
          v-for="tab in tabs"
          :key="tab.id"
          class="flex items-center gap-2 rounded-lg px-4 py-2 text-sm font-semibold"
          :class="
            activeTab === tab.id
              ? 'bg-slate-950 text-white dark:bg-brand-700'
              : 'text-slate-600 hover:bg-white dark:text-slate-300 dark:hover:bg-slate-900'
          "
          role="tab"
          :aria-selected="activeTab === tab.id"
          @click="activeTab = tab.id"
        >
          <component :is="tab.icon" :size="16" /> {{ tab.label }}
        </button>
      </div>

      <section
        v-if="activeTab === 'overview'"
        class="mt-6 grid gap-4 sm:grid-cols-2 xl:grid-cols-3"
      >
        <article
          v-for="[label, value] in overviewCards"
          :key="label"
          class="rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <p class="text-sm font-normal text-slate-500">{{ label }}</p>
          <p class="mt-2 text-3xl font-extrabold text-slate-950 dark:text-white">{{ value }}</p>
        </article>
      </section>

      <section v-else-if="activeTab === 'schools'" class="mt-6">
        <EmptyState
          v-if="!schoolsQuery.data.value?.length"
          title="No schools"
          description="No tenant records are available."
        />
        <DataTable v-else caption="Platform schools" :columns="schoolColumns">
          <tr v-for="school in schoolsQuery.data.value" :key="school.school_uuid">
            <td class="px-5 py-4">
              <p class="font-bold text-slate-900 dark:text-white">{{ school.name }}</p>
              <p class="text-xs text-slate-600 dark:text-slate-300">
                {{ school.school_code ?? 'No school code' }}
              </p>
            </td>
            <td class="px-5 py-4">
              <p>{{ school.plan_name ?? 'No plan' }}</p>
              <p class="text-xs text-slate-600 dark:text-slate-300">
                {{ school.subscription_status ?? 'Unavailable' }} ·
                {{ formatDate(school.access_ends_at) }}
              </p>
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ school.teacher_count }} teachers · {{ school.section_count }} sections ·
              {{ school.member_count }} users
            </td>
            <td class="px-5 py-4">
              <StatusBadge :tone="school.status === 'active' ? 'success' : 'danger'">{{
                school.status
              }}</StatusBadge>
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu :label="`Actions for ${school.name}`">
                <TableActionMenuItem
                  :label="school.status === 'active' ? 'Suspend school' : 'Reactivate school'"
                  :icon="school.status === 'active' ? ShieldOff : ShieldCheck"
                  :tone="school.status === 'active' ? 'danger' : 'default'"
                  @select="openSchoolStatus(school)"
                />
              </TableActionMenu>
            </td>
          </tr>
        </DataTable>
      </section>

      <section v-else-if="activeTab === 'curriculum'" class="mt-6 space-y-4">
        <EmptyState
          v-if="!curriculumQuery.data.value?.length"
          title="Curriculum review queue is clear"
          description="School-submitted curriculum versions awaiting source review will appear here."
        />
        <DataTable
          v-else
          caption="Curriculum review queue"
          :columns="curriculumColumns"
          :total-label="`${curriculumQuery.data.value?.length ?? 0} pending review${curriculumQuery.data.value?.length === 1 ? '' : 's'}`"
        >
          <tr v-for="review in curriculumQuery.data.value ?? []" :key="review.version_uuid">
            <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
              {{ review.curriculum_name }} · {{ review.version_label }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ review.school_name }}</td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ review.requirement_count }} active
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ formatDate(review.submitted_at) }}
            </td>
            <td class="px-5 py-4">
              <a
                v-if="review.policy_reference?.startsWith('https://www.deped.gov.ph/')"
                :href="review.policy_reference"
                target="_blank"
                rel="noreferrer"
                class="font-semibold text-brand-700 underline underline-offset-2 dark:text-brand-400"
                >Official DepEd source</a
              >
              <StatusBadge v-else tone="warning">Source missing</StatusBadge>
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu :label="`Actions for ${review.curriculum_name}`">
                <TableActionMenuItem
                  label="Review"
                  :icon="BookOpenCheck"
                  @select="openCurriculumReview(review)"
                />
              </TableActionMenu>
            </td>
          </tr>
        </DataTable>
      </section>

      <section v-else-if="activeTab === 'billing'" class="mt-6 space-y-4">
        <EmptyState
          v-if="!billingQuery.data.value?.length"
          title="Billing queue is clear"
          description="Pending manual billing requests will appear here."
        />
        <DataTable
          v-else
          caption="Billing review queue"
          :columns="billingColumns"
          :total-label="`${billingQuery.data.value?.length ?? 0} pending request${billingQuery.data.value?.length === 1 ? '' : 's'}`"
        >
          <tr v-for="request in billingQuery.data.value ?? []" :key="request.request_uuid">
            <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
              {{ request.school_name }}
              <span v-if="request.notes" class="mt-1 block text-xs font-normal text-slate-500">
                {{ request.notes }}
              </span>
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ request.plan_name }}</td>
            <td class="px-5 py-4 capitalize text-slate-600 dark:text-slate-300">
              {{ request.requested_interval }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ formatDate(request.created_at) }}
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu :label="`Actions for ${request.school_name} billing request`">
                <TableActionMenuItem
                  label="Review"
                  :icon="CreditCard"
                  @select="openBillingReview(request)"
                />
              </TableActionMenu>
            </td>
          </tr>
        </DataTable>
      </section>

      <section v-else-if="activeTab === 'plans'" class="mt-6">
        <div class="mb-4 flex justify-end">
          <BaseButton @click="openPlan()"><Plus :size="16" /> New plan</BaseButton>
        </div>
        <DataTable
          caption="Subscription plans"
          :columns="planColumns"
          :total-label="`${plansQuery.data.value?.length ?? 0} plan${plansQuery.data.value?.length === 1 ? '' : 's'}`"
        >
          <tr v-for="plan in plansQuery.data.value ?? []" :key="plan.plan_uuid">
            <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
              {{ plan.name }}
              <span class="mt-1 block text-xs font-normal text-slate-500">{{ plan.code }}</span>
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{
                plan.monthly_price_minor === null
                  ? 'Not configured'
                  : `${plan.currency} ${(plan.monthly_price_minor / 100).toLocaleString()}`
              }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{
                plan.annual_price_minor === null
                  ? 'Not configured'
                  : `${plan.currency} ${(plan.annual_price_minor / 100).toLocaleString()}`
              }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ plan.entitlements.max_teachers?.limit ?? '—' }} teachers ·
              {{ plan.entitlements.max_sections?.limit ?? '—' }} sections ·
              {{ plan.entitlements.max_users?.limit ?? '—' }} users
            </td>
            <td class="px-5 py-4">
              <StatusBadge :tone="plan.is_active ? 'success' : 'neutral'">
                {{ plan.is_active ? 'Active' : 'Inactive' }}
              </StatusBadge>
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu :label="`Actions for ${plan.name}`">
                <TableActionMenuItem label="Edit plan" :icon="Pencil" @select="openPlan(plan)" />
              </TableActionMenu>
            </td>
          </tr>
        </DataTable>
      </section>

      <section v-else class="mt-6">
        <EmptyState
          v-if="!auditQuery.data.value?.length"
          title="No platform audit events"
          description="Privileged operations will appear here."
        />
        <DataTable
          v-else
          caption="Platform audit log"
          :columns="auditColumns"
          :total-label="`${auditQuery.data.value.length} audit event${auditQuery.data.value.length === 1 ? '' : 's'}`"
        >
          <tr v-for="entry in auditQuery.data.value" :key="entry.audit_uuid">
            <td class="px-5 py-4 font-mono font-semibold text-slate-900 dark:text-white">
              {{ entry.action }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ entry.school_name ?? 'Platform-wide' }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ entry.resource_type }}</td>
            <td class="px-5 py-4 font-mono text-xs text-slate-600 dark:text-slate-300">
              {{ entry.correlation_uuid }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ formatDate(entry.created_at) }}
            </td>
          </tr>
        </DataTable>
      </section>
    </main>

    <FormDrawer
      :open="drawerMode === 'school-status'"
      :title="selectedSchool?.status === 'active' ? 'Suspend school' : 'Reactivate school'"
      :description="selectedSchool?.name"
      @close="closeDrawer"
    >
      <form id="school-status-form" @submit.prevent="submitSchoolStatus">
        <AppAlert tone="warning"
          >Suspension immediately removes the school from member workspace selection. Records are
          retained and can be reactivated.</AppAlert
        >
        <AppAlert v-if="submissionError" tone="danger" class="mt-4">{{ submissionError }}</AppAlert>
      </form>
      <template #footer
        ><div class="form-drawer-actions">
          <BaseButton variant="secondary" @click="closeDrawer">Cancel</BaseButton
          ><BaseButton type="submit" form="school-status-form">Confirm status change</BaseButton>
        </div></template
      >
    </FormDrawer>

    <FormDrawer
      :open="drawerMode === 'curriculum-review'"
      title="Review curriculum version"
      :description="
        selectedCurriculum
          ? `${selectedCurriculum.school_name} · ${selectedCurriculum.curriculum_name} · ${selectedCurriculum.version_label}`
          : undefined
      "
      :close-disabled="curriculumForm.isSubmitting.value"
      @close="closeDrawer"
    >
      <form id="curriculum-review-form" class="space-y-5" @submit="submitCurriculumReview">
        <AppAlert
          v-if="selectedCurriculum?.policy_reference?.startsWith('https://www.deped.gov.ph/')"
          title="Source review required"
        >
          Approval asserts that the cited source supports every configured subject, grade, meeting,
          duration, and effective date. Review all
          {{ selectedCurriculum.requirement_count }} active requirements before deciding.
          <a
            :href="selectedCurriculum.policy_reference"
            target="_blank"
            rel="noreferrer"
            class="ml-1 font-semibold underline underline-offset-2"
            >Open official source</a
          >.
        </AppAlert>
        <AppAlert v-else tone="warning" title="Official source missing">
          Approval is blocked by the database until the school supplies an HTTPS URL on
          deped.gov.ph. Return this version for correction.
        </AppAlert>
        <label class="block" for="curriculum-review-decision">
          <span class="form-label">Decision</span>
          <select
            id="curriculum-review-decision"
            v-model="curriculumDecision"
            class="form-input"
            :aria-invalid="Boolean(curriculumForm.errors.value.decision)"
          >
            <option value="approved">Approve as source-verified</option>
            <option value="rejected">Return for correction</option>
          </select>
        </label>
        <label class="block" for="curriculum-review-notes">
          <span class="form-label">Review notes</span>
          <textarea
            id="curriculum-review-notes"
            v-model="curriculumReviewNotes"
            rows="5"
            maxlength="1000"
            class="form-input"
            :aria-invalid="Boolean(curriculumForm.errors.value.review_notes)"
            :aria-describedby="
              curriculumForm.errors.value.review_notes
                ? 'curriculum-review-notes-error'
                : 'curriculum-review-notes-help'
            "
          ></textarea>
          <span
            id="curriculum-review-notes-help"
            class="mt-1 block text-xs leading-5 text-slate-500 dark:text-slate-400"
            >Record the provisions checked or the exact corrections required.</span
          >
          <span
            v-if="curriculumForm.errors.value.review_notes"
            id="curriculum-review-notes-error"
            class="form-error"
            >{{ curriculumForm.errors.value.review_notes }}</span
          >
        </label>
        <AppAlert v-if="submissionError" tone="danger">{{ submissionError }}</AppAlert>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="curriculumForm.isSubmitting.value"
            @click="closeDrawer"
            >Cancel</BaseButton
          >
          <BaseButton
            type="submit"
            form="curriculum-review-form"
            :disabled="curriculumForm.isSubmitting.value"
            >{{ curriculumForm.isSubmitting.value ? 'Saving…' : 'Record decision' }}</BaseButton
          >
        </div>
      </template>
    </FormDrawer>

    <FormDrawer
      :open="drawerMode === 'billing-review'"
      title="Review billing request"
      :description="
        selectedBilling
          ? `${selectedBilling.school_name} · ${selectedBilling.plan_name}`
          : undefined
      "
      :close-disabled="billingForm.isSubmitting.value"
      @close="closeDrawer"
    >
      <form id="billing-review-form" class="space-y-5" @submit="submitBilling">
        <label class="block"
          ><span class="form-label">Decision</span
          ><select
            v-model="billingDecision"
            class="form-input"
            :aria-invalid="Boolean(billingForm.errors.value.decision)"
          >
            <option value="approved">Approve and activate</option>
            <option value="rejected">Reject request</option></select
          ><span v-if="billingForm.errors.value.decision" class="form-error">{{
            billingForm.errors.value.decision
          }}</span></label
        >
        <label v-if="billingDecision === 'approved'" class="block"
          ><span class="form-label">Access ends</span
          ><input
            v-model="periodEndsAt"
            type="date"
            class="form-input"
            :aria-invalid="Boolean(billingForm.errors.value.period_ends_at)"
          /><span v-if="billingForm.errors.value.period_ends_at" class="form-error">{{
            billingForm.errors.value.period_ends_at
          }}</span></label
        >
        <label v-if="billingDecision === 'approved'" class="block"
          ><span class="form-label">Grace days</span
          ><input
            v-model="graceDays"
            type="number"
            min="0"
            max="30"
            class="form-input"
            :aria-invalid="Boolean(billingForm.errors.value.grace_days)"
          /><span v-if="billingForm.errors.value.grace_days" class="form-error">{{
            billingForm.errors.value.grace_days
          }}</span></label
        >
        <label class="block"
          ><span class="form-label">Invoice or payment reference</span
          ><input
            v-model="externalReference"
            class="form-input"
            :aria-invalid="Boolean(billingForm.errors.value.external_reference)"
          /><span v-if="billingForm.errors.value.external_reference" class="form-error">{{
            billingForm.errors.value.external_reference
          }}</span></label
        >
        <label class="block"
          ><span class="form-label">Review notes</span
          ><textarea
            v-model="reviewNotes"
            rows="4"
            class="form-input"
            :aria-invalid="Boolean(billingForm.errors.value.review_notes)"
          /><span v-if="billingForm.errors.value.review_notes" class="form-error">{{
            billingForm.errors.value.review_notes
          }}</span></label
        >
        <AppAlert v-if="submissionError" tone="danger">{{ submissionError }}</AppAlert>
      </form>
      <template #footer
        ><div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="billingForm.isSubmitting.value"
            @click="closeDrawer"
            >Cancel</BaseButton
          ><BaseButton
            type="submit"
            form="billing-review-form"
            :disabled="billingForm.isSubmitting.value"
            >{{ billingForm.isSubmitting.value ? 'Saving…' : 'Record decision' }}</BaseButton
          >
        </div></template
      >
    </FormDrawer>

    <FormDrawer
      :open="drawerMode === 'plan'"
      title="Subscription plan"
      description="Configure pricing and server-enforced limits. Prices are stored in minor currency units."
      :close-disabled="planForm.isSubmitting.value"
      @close="closeDrawer"
    >
      <form id="plan-form" class="space-y-5" @submit="submitPlan">
        <div class="grid gap-4 sm:grid-cols-2">
          <label class="block"
            ><span class="form-label"
              >Code <span class="font-normal text-slate-400">(suggested automatically)</span></span
            ><input
              id="plan-code"
              v-model="planFields.code.value"
              class="form-input"
              placeholder="Generated from the plan name"
              :aria-invalid="Boolean(planForm.errors.value.code)"
              @input="planCodeWasEdited = true"
            /><span v-if="planForm.errors.value.code" class="form-error">{{
              planForm.errors.value.code
            }}</span></label
          ><label class="block"
            ><span class="form-label">Name</span
            ><input
              id="plan-name"
              v-model="planFields.name.value"
              class="form-input"
              :aria-invalid="Boolean(planForm.errors.value.name)"
            /><span v-if="planForm.errors.value.name" class="form-error">{{
              planForm.errors.value.name
            }}</span></label
          >
        </div>
        <label class="block"
          ><span class="form-label">Description</span
          ><textarea
            v-model="planFields.description.value"
            rows="3"
            class="form-input"
            :aria-invalid="Boolean(planForm.errors.value.description)"
          /><span v-if="planForm.errors.value.description" class="form-error">{{
            planForm.errors.value.description
          }}</span></label
        >
        <div class="grid gap-4 sm:grid-cols-3">
          <label
            ><span class="form-label">Currency</span
            ><input
              v-model="planFields.currency.value"
              class="form-input"
              :aria-invalid="Boolean(planForm.errors.value.currency)" /></label
          ><label
            ><span class="form-label">Monthly price</span
            ><input
              v-model="planFields.monthly_price.value"
              type="number"
              min="0"
              step="0.01"
              class="form-input"
              :aria-invalid="Boolean(planForm.errors.value.monthly_price)" /></label
          ><label
            ><span class="form-label">Annual price</span
            ><input
              v-model="planFields.annual_price.value"
              type="number"
              min="0"
              step="0.01"
              class="form-input"
              :aria-invalid="Boolean(planForm.errors.value.annual_price)"
          /></label>
        </div>
        <div class="grid gap-4 sm:grid-cols-2">
          <label
            ><span class="form-label">Trial days</span
            ><input
              v-model="planFields.trial_days.value"
              type="number"
              min="0"
              max="90"
              class="form-input"
              :aria-invalid="Boolean(planForm.errors.value.trial_days)" /></label
          ><label class="flex items-center gap-3 pt-7"
            ><input v-model="planFields.is_active.value" type="checkbox" />
            <span class="font-normal text-slate-700 dark:text-slate-300"
              >Plan is active</span
            ></label
          >
        </div>
        <div class="border-t border-slate-200 pt-5 dark:border-slate-800">
          <h3 class="font-bold text-slate-950 dark:text-white">Usage limits</h3>
          <div class="mt-4 grid gap-4 sm:grid-cols-2">
            <label
              v-for="field in [
                'max_teachers',
                'max_sections',
                'max_users',
                'max_schedule_versions',
              ]"
              :key="field"
              ><span class="form-label">{{ field.replaceAll('_', ' ') }}</span
              ><input
                v-model="planFields[field as keyof typeof planFields].value"
                type="number"
                min="1"
                class="form-input"
                :aria-invalid="
                  Boolean(planForm.errors.value[field as keyof typeof planForm.errors.value])
                "
            /></label>
          </div>
        </div>
        <fieldset class="border-t border-slate-200 pt-5 dark:border-slate-800">
          <legend class="font-normal text-slate-950 dark:text-white">Features</legend>
          <div class="mt-3 space-y-3">
            <label
              v-for="field in ['imports', 'reports', 'advanced_solver']"
              :key="field"
              class="flex items-center gap-3"
              ><input
                v-model="planFields[field as keyof typeof planFields].value"
                type="checkbox"
              /><span class="font-normal text-slate-700 dark:text-slate-300">{{
                field.replaceAll('_', ' ')
              }}</span></label
            >
          </div>
        </fieldset>
        <AppAlert v-if="submissionError" tone="danger">{{ submissionError }}</AppAlert>
      </form>
      <template #footer
        ><div class="form-drawer-actions">
          <BaseButton
            variant="secondary"
            :disabled="planForm.isSubmitting.value"
            @click="closeDrawer"
            >Cancel</BaseButton
          ><BaseButton type="submit" form="plan-form" :disabled="planForm.isSubmitting.value">{{
            planForm.isSubmitting.value
              ? planForm.values.plan_uuid
                ? 'Updating…'
                : 'Saving…'
              : planForm.values.plan_uuid
                ? 'Update'
                : 'Save'
          }}</BaseButton>
        </div></template
      >
    </FormDrawer>
  </div>
</template>
