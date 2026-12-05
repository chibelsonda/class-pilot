<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import { Menu, MenuButton, MenuItem, MenuItems, TransitionRoot } from '@headlessui/vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { formatDistanceToNow } from 'date-fns';
import { Bell, CalendarCheck2, CheckCheck, LoaderCircle, Settings2 } from 'lucide-vue-next';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import { useToast } from '@/shared/composables/useToast';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useContextStore } from '@/features/settings/stores/context';
import type { NotificationApiRow } from '@/shared/types/database';
import {
  notificationPreferencesSchema,
  type NotificationPreferencesValues,
} from '../schemas/preferences';
import {
  getNotificationCenter,
  getNotificationPreferences,
  markNotificationsRead,
  saveNotificationPreferences,
} from '../services/notificationsService';

const context = useContextStore();
const router = useRouter();
const queryClient = useQueryClient();
const toast = useToast();
const preferencesOpen = ref(false);
const preferenceError = ref<string | null>(null);
const schoolUuid = computed(() => context.activeSchoolUuid);

const notificationQuery = useQuery({
  queryKey: computed(() => ['notification-center', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select an active school.');
    return getNotificationCenter(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
  refetchInterval: 30_000,
  refetchOnWindowFocus: true,
});

const preferencesQuery = useQuery({
  queryKey: computed(() => ['notification-preferences', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select an active school.');
    return getNotificationPreferences(schoolUuid.value);
  },
  enabled: computed(() => Boolean(preferencesOpen.value && schoolUuid.value)),
});

const readMutation = useMutation({
  mutationFn: async (notificationUuid: string | null) => {
    if (!schoolUuid.value) throw new Error('Select an active school.');
    return markNotificationsRead(schoolUuid.value, notificationUuid);
  },
  onSuccess: async () => {
    await queryClient.invalidateQueries({ queryKey: ['notification-center', schoolUuid.value] });
  },
});

const { defineField, errors, handleSubmit, isSubmitting, resetForm } =
  useForm<NotificationPreferencesValues>({
    validationSchema: toTypedSchema(notificationPreferencesSchema),
    initialValues: {
      schedule_submitted: true,
      schedule_approved: true,
      schedule_changes_requested: true,
      schedule_published: true,
      email_enabled: false,
    },
  });

const [scheduleSubmitted] = defineField('schedule_submitted');
const [scheduleApproved] = defineField('schedule_approved');
const [scheduleChangesRequested] = defineField('schedule_changes_requested');
const [schedulePublished] = defineField('schedule_published');
const [emailEnabled] = defineField('email_enabled');

watch(
  () => preferencesQuery.data.value,
  (preferences) => {
    if (preferences) resetForm({ values: preferences });
  },
  { immediate: true },
);

function relativeTime(value: string): string {
  return formatDistanceToNow(new Date(value), { addSuffix: true });
}

function openPreferences(): void {
  preferenceError.value = null;
  preferencesOpen.value = true;
}

function closePreferences(): void {
  if (!isSubmitting.value) preferencesOpen.value = false;
}

async function openNotification(notification: NotificationApiRow): Promise<void> {
  if (!notification.read_at) await readMutation.mutateAsync(notification.notification_uuid);
  await router.push({ name: 'timetable' });
}

const submitPreferences = handleSubmit(async (values) => {
  if (!schoolUuid.value) return;
  preferenceError.value = null;
  try {
    const saved = await saveNotificationPreferences(schoolUuid.value, values);
    resetForm({ values: saved });
    preferencesOpen.value = false;
    toast.success('Notification preferences saved.');
    await queryClient.invalidateQueries({
      queryKey: ['notification-preferences', schoolUuid.value],
    });
  } catch (error) {
    preferenceError.value =
      error instanceof Error ? error.message : 'Notification preferences could not be saved.';
  }
});

const preferenceOptions = computed(() => [
  {
    id: 'preference-submitted',
    field: scheduleSubmitted,
    error: errors.value.schedule_submitted,
    title: 'Schedule submitted',
    description: 'Notify me when a schedule is ready for approval.',
  },
  {
    id: 'preference-approved',
    field: scheduleApproved,
    error: errors.value.schedule_approved,
    title: 'Schedule approved',
    description: 'Notify me when my schedule is approved and ready to publish.',
  },
  {
    id: 'preference-changes',
    field: scheduleChangesRequested,
    error: errors.value.schedule_changes_requested,
    title: 'Changes requested',
    description: 'Notify me when an approver sends a schedule back for revision.',
  },
  {
    id: 'preference-published',
    field: schedulePublished,
    error: errors.value.schedule_published,
    title: 'Schedule published',
    description: 'Notify me when my schedule becomes the master timetable.',
  },
  {
    id: 'preference-email',
    field: emailEnabled,
    error: errors.value.email_enabled,
    title: 'Email delivery',
    description: 'Also send enabled in-app notifications to my account email address.',
  },
]);

const notificationButtonLabel = computed(() => {
  const count = notificationQuery.data.value?.unread_count ?? 0;
  return count ? `Open notifications, ${count} unread` : 'Open notifications';
});
</script>

<template>
  <Menu as="div" class="relative hidden sm:block">
    <MenuButton
      class="relative rounded-lg p-2.5 text-slate-500 hover:bg-slate-100 focus:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 dark:text-slate-300 dark:hover:bg-slate-800"
      :aria-label="notificationButtonLabel"
    >
      <Bell :size="19" />
      <span
        v-if="notificationQuery.data.value?.unread_count"
        class="absolute right-1 top-1 grid min-h-4 min-w-4 place-items-center rounded-full bg-red-600 px-1 text-[10px] font-bold leading-none text-white"
        aria-hidden="true"
      >
        {{ Math.min(notificationQuery.data.value.unread_count, 99) }}
      </span>
    </MenuButton>

    <TransitionRoot
      enter="transition duration-100"
      enter-from="scale-95 opacity-0"
      enter-to="scale-100 opacity-100"
      leave="transition duration-75"
      leave-from="scale-100 opacity-100"
      leave-to="scale-95 opacity-0"
    >
      <MenuItems
        class="absolute right-0 mt-2 w-[min(24rem,calc(100vw-2rem))] origin-top-right overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xl focus:outline-none dark:border-slate-700 dark:bg-slate-900"
      >
        <div
          class="flex items-center justify-between border-b border-slate-100 px-4 py-3 dark:border-slate-800"
        >
          <div>
            <p class="text-sm font-bold text-slate-950 dark:text-white">Notifications</p>
            <p class="mt-0.5 text-xs text-slate-500">
              {{ notificationQuery.data.value?.unread_count ?? 0 }} unread
            </p>
          </div>
          <button
            v-if="notificationQuery.data.value?.unread_count"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-md px-2 py-1.5 text-xs font-semibold text-brand-700 hover:bg-brand-50 dark:text-brand-300 dark:hover:bg-brand-950"
            :disabled="readMutation.isPending.value"
            @click="readMutation.mutate(null)"
          >
            <CheckCheck :size="15" /> Mark all read
          </button>
        </div>

        <div class="max-h-[26rem] overflow-y-auto">
          <div
            v-if="notificationQuery.isLoading.value"
            class="flex items-center justify-center gap-2 px-4 py-10 text-sm text-slate-500"
            role="status"
          >
            <LoaderCircle :size="18" class="animate-spin" /> Loading notifications…
          </div>
          <div
            v-else-if="notificationQuery.error.value"
            class="m-3 rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
            role="alert"
          >
            {{ notificationQuery.error.value.message }}
          </div>
          <div
            v-else-if="!notificationQuery.data.value?.notifications.length"
            class="px-6 py-10 text-center"
          >
            <span
              class="mx-auto grid size-10 place-items-center rounded-lg bg-slate-100 text-slate-500 dark:bg-slate-800"
            >
              <Bell :size="19" />
            </span>
            <p class="mt-3 text-sm font-semibold text-slate-900 dark:text-white">
              You’re all caught up
            </p>
            <p class="mt-1 text-xs leading-5 text-slate-500">
              Schedule workflow updates will appear here.
            </p>
          </div>
          <MenuItem
            v-for="notification in notificationQuery.data.value?.notifications ?? []"
            :key="notification.notification_uuid"
            v-slot="{ active }"
          >
            <button
              type="button"
              class="flex w-full gap-3 border-b border-slate-100 px-4 py-3 text-left last:border-0 dark:border-slate-800"
              :class="[
                active ? 'bg-slate-50 dark:bg-slate-800/70' : '',
                !notification.read_at ? 'bg-brand-50/60 dark:bg-brand-950/30' : '',
              ]"
              @click="openNotification(notification)"
            >
              <span
                class="mt-0.5 grid size-8 shrink-0 place-items-center rounded-lg bg-brand-100 text-brand-800 dark:bg-brand-950 dark:text-brand-300"
              >
                <CalendarCheck2 :size="17" />
              </span>
              <span class="min-w-0 flex-1">
                <span class="flex items-start justify-between gap-3">
                  <span class="text-sm font-semibold text-slate-950 dark:text-white">{{
                    notification.title
                  }}</span>
                  <span
                    v-if="!notification.read_at"
                    class="mt-1.5 size-2 shrink-0 rounded-full bg-brand-600"
                    aria-label="Unread"
                  />
                </span>
                <span class="mt-0.5 block text-xs leading-5 text-slate-600 dark:text-slate-400">{{
                  notification.body
                }}</span>
                <span class="mt-1 block text-[11px] font-medium text-slate-400">{{
                  relativeTime(notification.created_at)
                }}</span>
              </span>
            </button>
          </MenuItem>
        </div>

        <div class="border-t border-slate-100 p-2 dark:border-slate-800">
          <MenuItem v-slot="{ active }">
            <button
              type="button"
              class="flex w-full items-center gap-2 rounded-lg px-3 py-2 text-sm font-semibold text-slate-700 dark:text-slate-200"
              :class="{ 'bg-slate-100 dark:bg-slate-800': active }"
              @click="openPreferences"
            >
              <Settings2 :size="16" /> Notification preferences
            </button>
          </MenuItem>
        </div>
      </MenuItems>
    </TransitionRoot>
  </Menu>

  <FormDrawer
    :open="preferencesOpen"
    title="Notification preferences"
    description="Choose the schedule workflow updates you want to receive for this school."
    :close-disabled="isSubmitting"
    @close="closePreferences"
  >
    <div
      v-if="preferencesQuery.isLoading.value"
      class="flex items-center gap-2 text-sm text-slate-500"
      role="status"
    >
      <LoaderCircle :size="18" class="animate-spin" /> Loading preferences…
    </div>
    <div
      v-else-if="preferencesQuery.error.value"
      class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
      role="alert"
    >
      {{ preferencesQuery.error.value.message }}
    </div>
    <form v-else id="notification-preferences-form" class="space-y-3" @submit="submitPreferences">
      <label
        v-for="option in preferenceOptions"
        :key="option.id"
        :for="option.id"
        class="form-control-frame flex cursor-pointer items-start gap-3 rounded-xl border p-4 transition hover:bg-slate-50 dark:hover:bg-slate-900"
        :aria-invalid="Boolean(option.error)"
        :class="option.error ? 'border-red-500 ring-1 ring-red-500' : ''"
      >
        <input
          :id="option.id"
          v-model="option.field.value"
          type="checkbox"
          class="mt-0.5 size-4 rounded border-slate-300 text-brand-700 focus:ring-brand-600"
          :aria-invalid="Boolean(option.error)"
          :aria-describedby="option.error ? `${option.id}-error` : undefined"
        />
        <span>
          <span class="block text-sm font-semibold text-slate-900 dark:text-white">{{
            option.title
          }}</span>
          <span class="mt-1 block text-sm leading-6 text-slate-500">{{ option.description }}</span>
          <span
            v-if="option.error"
            :id="`${option.id}-error`"
            class="mt-1 block text-sm text-red-600"
            >{{ option.error }}</span
          >
        </span>
      </label>
      <div
        v-if="preferenceError"
        class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
        role="alert"
      >
        {{ preferenceError }}
      </div>
    </form>
    <template #footer>
      <div class="form-drawer-actions">
        <BaseButton variant="secondary" :disabled="isSubmitting" @click="closePreferences"
          >Cancel</BaseButton
        >
        <BaseButton
          type="submit"
          form="notification-preferences-form"
          :disabled="isSubmitting || preferencesQuery.isLoading.value"
        >
          {{ isSubmitting ? 'Updating…' : 'Update' }}
        </BaseButton>
      </div>
    </template>
  </FormDrawer>
</template>
