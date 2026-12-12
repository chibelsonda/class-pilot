<script setup lang="ts">
import { computed, ref } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { CalendarClock, Check, CreditCard, Gauge, ReceiptText, X } from 'lucide-vue-next';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import { useContextStore } from '@/features/settings/stores/context';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useToast } from '@/shared/composables/useToast';
import { subscriptionChangeSchema } from '../schemas/subscription';
import { billingProvider } from '../services/billingProvider';
import {
  getSchoolSubscription,
  listBillingRequests,
  listSubscriptionPlans,
  type BillingRequestDto,
} from '../services/subscriptionsService';

const context = useContextStore();
const queryClient = useQueryClient();
const drawerOpen = ref(false);
const submissionError = ref<string | null>(null);
const toast = useToast();
const schoolUuid = computed(() => context.activeSchoolUuid);
const canManage = computed(() => context.activeSchool?.role_codes.includes('school_administrator'));
const requestColumns = computed(() => [
  { key: 'plan', label: 'Plan' },
  { key: 'interval', label: 'Billing interval' },
  { key: 'requested', label: 'Requested' },
  { key: 'status', label: 'Status' },
  ...(canManage.value
    ? [{ key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' }]
    : []),
]);

const subscriptionQuery = useQuery({
  queryKey: computed(() => ['school-subscription', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading its subscription.');
    return getSchoolSubscription(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});
const plansQuery = useQuery({
  queryKey: ['subscription-plans'],
  queryFn: listSubscriptionPlans,
});
const requestsQuery = useQuery({
  queryKey: computed(() => ['billing-requests', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading billing requests.');
    return listBillingRequests(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(subscriptionChangeSchema),
  initialValues: { plan_uuid: '', billing_interval: 'annual' as const, notes: '' },
});
const [planUuid] = defineField('plan_uuid');
const [billingInterval] = defineField('billing_interval');
const [notes] = defineField('notes');

const statusTone = computed(() => {
  const status = subscriptionQuery.data.value?.status;
  if (status === 'active' || status === 'trialing') return 'success';
  if (status === 'grace_period') return 'warning';
  return 'danger';
});
const statusLabel = computed(() =>
  (subscriptionQuery.data.value?.status ?? 'unknown')
    .replaceAll('_', ' ')
    .replace(/\b\w/g, (letter) => letter.toUpperCase()),
);
const usageRows = computed(() => {
  const subscription = subscriptionQuery.data.value;
  if (!subscription) return [];
  return [
    ['Teachers', subscription.usage.teachers, subscription.entitlements.max_teachers?.limit],
    ['Sections', subscription.usage.sections, subscription.entitlements.max_sections?.limit],
    ['Users', subscription.usage.users, subscription.entitlements.max_users?.limit],
    [
      'Schedule versions',
      subscription.usage.schedule_versions,
      subscription.entitlements.max_schedule_versions?.limit,
    ],
  ] as Array<[string, number, number | null | undefined]>;
});

function formatDate(value: string | null): string {
  if (!value) return 'Not set';
  return new Intl.DateTimeFormat('en-PH', { dateStyle: 'medium' }).format(new Date(value));
}

function formatPrice(
  value: number | null,
  currency: string,
  interval: 'monthly' | 'annual',
): string {
  if (value === null) return 'Contact billing';
  return `${new Intl.NumberFormat('en-PH', { style: 'currency', currency }).format(value / 100)} / ${
    interval === 'annual' ? 'year' : 'month'
  }`;
}

function requestStatusTone(status: BillingRequestDto['status']): 'success' | 'warning' | 'neutral' {
  if (status === 'approved') return 'success';
  if (status === 'pending') return 'warning';
  return 'neutral';
}

function openRequestDrawer(): void {
  const current = subscriptionQuery.data.value;
  resetForm({
    values: {
      plan_uuid: current?.plan_uuid ?? plansQuery.data.value?.[0]?.plan_uuid ?? '',
      billing_interval: current?.billing_interval ?? 'annual',
      notes: '',
    },
  });
  submissionError.value = null;
  drawerOpen.value = true;
}

function closeDrawer(): void {
  drawerOpen.value = false;
  submissionError.value = null;
}

const submitRequest = handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  submissionError.value = null;
  try {
    await billingProvider.requestChange(schoolUuid.value, values);
    await queryClient.invalidateQueries({ queryKey: ['billing-requests', schoolUuid.value] });
    toast.success('Your billing request was recorded for platform review.');
    closeDrawer();
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The request could not be sent.';
  }
});

async function cancelRequest(requestUuid: string): Promise<void> {
  if (!schoolUuid.value) return;
  submissionError.value = null;
  try {
    await billingProvider.cancelRequest(schoolUuid.value, requestUuid);
    await queryClient.invalidateQueries({ queryKey: ['billing-requests', schoolUuid.value] });
    toast.success('The pending billing request was canceled.');
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The request could not be canceled.';
  }
}
</script>

<template>
  <section aria-labelledby="subscription-title">
    <div class="flex flex-col gap-5 lg:flex-row lg:items-end lg:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Administration</p>
        <h1
          id="subscription-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Subscription and usage
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Review the active plan, server-enforced limits, and manual billing requests for this
          school.
        </p>
      </div>
      <BaseButton v-if="canManage" @click="openRequestDrawer">
        <CreditCard :size="17" /> Request plan change
      </BaseButton>
    </div>

    <AppAlert v-if="subscriptionQuery.error.value" tone="danger" class="mt-6">
      {{ subscriptionQuery.error.value.message }}
    </AppAlert>
    <AppAlert v-if="plansQuery.error.value" tone="danger" class="mt-6">
      {{ plansQuery.error.value.message }}
    </AppAlert>
    <AppAlert v-if="requestsQuery.error.value" tone="danger" class="mt-6">
      {{ requestsQuery.error.value.message }}
    </AppAlert>
    <AppAlert v-if="submissionError && !drawerOpen" tone="danger" class="mt-6">
      {{ submissionError }}
    </AppAlert>

    <template v-if="subscriptionQuery.data.value">
      <div class="mt-8 grid gap-5 xl:grid-cols-[1.15fr_0.85fr]">
        <article
          class="rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <div class="flex flex-wrap items-start justify-between gap-4">
            <div>
              <p class="text-sm font-normal text-slate-500">Current plan</p>
              <h2 class="mt-1 text-2xl font-extrabold text-slate-950 dark:text-white">
                {{ subscriptionQuery.data.value.plan_name }}
              </h2>
            </div>
            <StatusBadge :tone="statusTone">{{ statusLabel }}</StatusBadge>
          </div>
          <dl class="mt-6 grid gap-4 sm:grid-cols-2">
            <div class="rounded-xl border border-slate-200 p-4 dark:border-slate-800">
              <dt class="text-xs font-normal uppercase tracking-wide text-slate-500">Billing</dt>
              <dd class="mt-1 font-bold text-slate-900 dark:text-white">
                {{
                  formatPrice(
                    subscriptionQuery.data.value.price_minor,
                    subscriptionQuery.data.value.currency,
                    subscriptionQuery.data.value.billing_interval,
                  )
                }}
              </dd>
            </div>
            <div class="rounded-xl border border-slate-200 p-4 dark:border-slate-800">
              <dt class="text-xs font-normal uppercase tracking-wide text-slate-500">
                Access through
              </dt>
              <dd class="mt-1 font-bold text-slate-900 dark:text-white">
                {{
                  formatDate(
                    subscriptionQuery.data.value.grace_ends_at ??
                      subscriptionQuery.data.value.current_period_ends_at ??
                      subscriptionQuery.data.value.trial_ends_at,
                  )
                }}
              </dd>
            </div>
          </dl>
          <AppAlert v-if="!subscriptionQuery.data.value.is_writable" tone="warning" class="mt-5">
            This workspace is read-only. Existing records and authorized exports remain available,
            but writes require an active subscription.
          </AppAlert>
        </article>

        <article
          class="rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <div class="flex items-center gap-3">
            <Gauge :size="20" class="text-brand-700 dark:text-brand-400" />
            <div>
              <h2 class="font-bold text-slate-950 dark:text-white">Usage limits</h2>
              <p class="text-sm text-slate-500">Checked by the database on protected writes.</p>
            </div>
          </div>
          <div class="mt-5 space-y-4">
            <div v-for="[label, used, limit] in usageRows" :key="label">
              <div class="flex justify-between gap-4 text-sm">
                <span class="font-normal text-slate-700 dark:text-slate-300">{{ label }}</span>
                <span class="text-slate-500">{{ used }} / {{ limit ?? 'Unlimited' }}</span>
              </div>
              <div class="mt-2 h-2 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800">
                <div
                  class="h-full rounded-full bg-brand-600"
                  :style="{ width: `${limit ? Math.min(100, (used / limit) * 100) : 0}%` }"
                />
              </div>
            </div>
          </div>
        </article>
      </div>

      <div class="mt-6 grid gap-5 lg:grid-cols-3">
        <article
          v-for="plan in plansQuery.data.value ?? []"
          :key="plan.plan_uuid"
          class="rounded-2xl border bg-white p-5 shadow-panel dark:bg-slate-900"
          :class="
            plan.plan_uuid === subscriptionQuery.data.value.plan_uuid
              ? 'border-brand-500 dark:border-brand-700'
              : 'border-slate-200 dark:border-slate-800'
          "
        >
          <div class="flex items-start justify-between gap-3">
            <h3 class="text-lg font-extrabold text-slate-950 dark:text-white">{{ plan.name }}</h3>
            <StatusBadge
              v-if="plan.plan_uuid === subscriptionQuery.data.value.plan_uuid"
              tone="success"
              >Current</StatusBadge
            >
          </div>
          <p class="mt-2 min-h-12 text-sm leading-6 text-slate-500">{{ plan.description }}</p>
          <p class="mt-4 font-bold text-slate-900 dark:text-white">
            {{ formatPrice(plan.annual_price_minor, plan.currency, 'annual') }}
          </p>
          <ul class="mt-4 space-y-2 text-sm text-slate-600 dark:text-slate-300">
            <li v-for="(entitlement, key) in plan.entitlements" :key="key" class="flex gap-2">
              <Check
                v-if="entitlement.enabled"
                :size="16"
                class="mt-0.5 shrink-0 text-brand-600 dark:text-brand-300"
              />
              <X v-else :size="16" class="mt-0.5 shrink-0 text-slate-400" />
              <span>
                {{ String(key).replaceAll('_', ' ')
                }}<template v-if="entitlement.limit !== null">: {{ entitlement.limit }}</template
                ><template v-else-if="!entitlement.enabled">: not included</template>
              </span>
            </li>
          </ul>
        </article>
      </div>
    </template>

    <div class="mt-8">
      <div class="mb-3 flex items-center gap-3">
        <ReceiptText :size="19" class="text-brand-700 dark:text-brand-400" />
        <div>
          <h2 class="font-bold text-slate-950 dark:text-white">Billing requests</h2>
          <p class="text-sm text-slate-500">Manual requests never represent a completed payment.</p>
        </div>
      </div>
      <EmptyState
        v-if="!requestsQuery.isLoading.value && !(requestsQuery.data.value?.length ?? 0)"
        title="No billing requests"
        description="Plan-change requests and their review status will appear here."
      />
      <DataTable
        v-else
        caption="Billing requests"
        :columns="requestColumns"
        :total-label="`${requestsQuery.data.value?.length ?? 0} billing request${requestsQuery.data.value?.length === 1 ? '' : 's'}`"
      >
        <tr v-for="request in requestsQuery.data.value ?? []" :key="request.request_uuid">
          <td class="px-5 py-4 font-semibold text-slate-900 dark:text-white">
            {{ request.plan_name }}
          </td>
          <td class="px-5 py-4 capitalize text-slate-600 dark:text-slate-300">
            {{ request.requested_interval }}
          </td>
          <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
            {{ formatDate(request.created_at) }}
          </td>
          <td class="px-5 py-4">
            <StatusBadge :tone="requestStatusTone(request.status)">{{
              request.status
            }}</StatusBadge>
          </td>
          <td v-if="canManage" class="px-5 py-4 text-right">
            <TableActionMenu
              v-if="request.status === 'pending'"
              :label="`Actions for ${request.plan_name} request`"
            >
              <TableActionMenuItem
                label="Cancel request"
                :icon="X"
                tone="danger"
                @select="cancelRequest(request.request_uuid)"
              />
            </TableActionMenu>
            <span v-else class="text-slate-400">—</span>
          </td>
        </tr>
      </DataTable>
    </div>

    <FormDrawer
      :open="drawerOpen"
      title="Request a plan change"
      description="This creates a manual billing request for platform review. It does not charge a payment method."
      :close-disabled="isSubmitting"
      @close="closeDrawer"
    >
      <form id="subscription-request-form" class="space-y-5" @submit="submitRequest">
        <label class="block">
          <span class="form-label">Plan</span>
          <select v-model="planUuid" class="form-input" :aria-invalid="Boolean(errors.plan_uuid)">
            <option value="" disabled>Select a plan</option>
            <option
              v-for="plan in plansQuery.data.value ?? []"
              :key="plan.plan_uuid"
              :value="plan.plan_uuid"
            >
              {{ plan.name }}
            </option>
          </select>
          <span v-if="errors.plan_uuid" class="form-error">{{ errors.plan_uuid }}</span>
        </label>
        <fieldset>
          <legend class="form-label">Billing interval</legend>
          <div class="grid grid-cols-2 gap-3">
            <label
              v-for="interval in ['monthly', 'annual']"
              :key="interval"
              class="form-control-frame flex cursor-pointer items-center gap-3 rounded-xl border p-3"
            >
              <input v-model="billingInterval" type="radio" :value="interval" />
              <span class="font-normal capitalize text-slate-800 dark:text-slate-200">{{
                interval
              }}</span>
            </label>
          </div>
          <span v-if="errors.billing_interval" class="form-error">{{
            errors.billing_interval
          }}</span>
        </fieldset>
        <label class="block">
          <span class="form-label"
            >Billing notes <span class="font-normal text-slate-400">(optional)</span></span
          >
          <textarea
            v-model="notes"
            rows="5"
            class="form-input"
            :aria-invalid="Boolean(errors.notes)"
            placeholder="Invoice contact, purchase-order process, or other billing context."
          />
          <span v-if="errors.notes" class="form-error">{{ errors.notes }}</span>
        </label>
        <AppAlert v-if="submissionError" tone="danger">{{ submissionError }}</AppAlert>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="closeDrawer"
            >Cancel</BaseButton
          >
          <BaseButton type="submit" form="subscription-request-form" :disabled="isSubmitting">
            <CalendarClock :size="17" /> {{ isSubmitting ? 'Sending…' : 'Send request' }}
          </BaseButton>
        </div>
      </template>
    </FormDrawer>
  </section>
</template>
