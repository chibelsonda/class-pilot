<script setup lang="ts">
import { computed, ref } from 'vue';
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import { Check, Clipboard, MailPlus, Pencil, RotateCcw, ShieldCheck, Users } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import DataTable from '@/shared/components/ui/DataTable.vue';
import EmptyState from '@/shared/components/feedback/EmptyState.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import TableActionMenu from '@/shared/components/ui/TableActionMenu.vue';
import TableActionMenuItem from '@/shared/components/ui/TableActionMenuItem.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import { useToast } from '@/shared/composables/useToast';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useContextStore } from '@/features/settings/stores/context';
import { invitationSchema } from '../schemas/invitation';
import {
  memberLifecycleSchema,
  type MemberLifecycleValues,
  type SchoolRoleCode,
} from '../schemas/member';
import {
  inviteMember,
  listInvitations,
  listMembers,
  revokeInvitation,
  updateMember,
  type CreatedInvitationDto,
  type InvitationDto,
  type SchoolMemberDto,
} from '../services/membersService';

const context = useContextStore();
const queryClient = useQueryClient();
const toast = useToast();
const copied = ref(false);
const drawerOpen = ref(false);
const createdInvitation = ref<CreatedInvitationDto | null>(null);
const submissionError = ref<string | null>(null);
const memberDrawerOpen = ref(false);
const editingMember = ref<SchoolMemberDto | null>(null);
const memberSubmissionError = ref<string | null>(null);
const schoolUuid = computed(() => context.activeSchoolUuid);
const memberColumns = [
  { key: 'name', label: 'Name' },
  { key: 'email', label: 'Email' },
  { key: 'roles', label: 'Roles' },
  { key: 'status', label: 'Status' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;
const invitationColumns = [
  { key: 'email', label: 'Email' },
  { key: 'role', label: 'Role' },
  { key: 'expires', label: 'Expires' },
  { key: 'delivery', label: 'Delivery' },
  { key: 'status', label: 'Status' },
  { key: 'actions', label: 'Actions', headerClass: 'w-20 text-right' },
] as const;

const roleOptions: Array<{ value: SchoolRoleCode; label: string }> = [
  { value: 'school_administrator', label: 'School administrator' },
  { value: 'principal', label: 'Principal' },
  { value: 'school_scheduler', label: 'School scheduler' },
  { value: 'department_head', label: 'Department head' },
  { value: 'teacher', label: 'Teacher' },
  { value: 'viewer', label: 'Viewer' },
];

const members = useQuery({
  queryKey: computed(() => ['school-members', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before managing members.');
    return listMembers(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const invitations = useQuery({
  queryKey: computed(() => ['school-invitations', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before managing invitations.');
    return listInvitations(schoolUuid.value);
  },
  enabled: computed(() => Boolean(schoolUuid.value)),
});

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(invitationSchema),
  initialValues: { email: '', role_code: 'school_scheduler' as const },
});
const [email] = defineField('email');
const [roleCode] = defineField('role_code');

const {
  defineField: defineMemberField,
  errors: memberErrors,
  handleSubmit: handleMemberSubmit,
  isSubmitting: memberSubmitting,
  resetForm: resetMemberForm,
} = useForm<MemberLifecycleValues>({
  validationSchema: toTypedSchema(memberLifecycleSchema),
  initialValues: { role_codes: ['viewer'], status: 'active' },
});
const [memberRoleCodes] = defineMemberField('role_codes');
const [memberStatus] = defineMemberField('status');

const createInvitation = handleSubmit(async (values) => {
  submissionError.value = null;
  createdInvitation.value = null;
  if (!schoolUuid.value) return;
  try {
    const created = await inviteMember({ school_uuid: schoolUuid.value, ...values });
    createdInvitation.value = created;
    await queryClient.invalidateQueries({ queryKey: ['school-invitations', schoolUuid.value] });
    if (created.delivery_status === 'sent') {
      toast.success(`Invitation emailed to ${created.email}.`);
      closeInvitationDrawer();
      return;
    }
    resetForm({ values: { email: '', role_code: 'school_scheduler' } });
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Invitation creation failed.';
  }
});

const revokeMutation = useMutation({
  mutationFn: async (invitationUuid: string) => {
    if (!schoolUuid.value) throw new Error('Select a school first.');
    await revokeInvitation(schoolUuid.value, invitationUuid);
  },
  onSuccess: async () => {
    await queryClient.invalidateQueries({ queryKey: ['school-invitations', schoolUuid.value] });
  },
});

async function copyClaimCode(): Promise<void> {
  if (!createdInvitation.value) return;
  await navigator.clipboard.writeText(createdInvitation.value.claim_code);
  copied.value = true;
  window.setTimeout(() => (copied.value = false), 1800);
}

function roleLabel(roleCodeValue: string): string {
  return roleCodeValue.replaceAll('_', ' ').replace(/\b\w/g, (letter) => letter.toUpperCase());
}

function deliveryLabel(status: InvitationDto['delivery_status']): string {
  return {
    not_requested: 'Manual delivery',
    pending: 'Email pending',
    sent: 'Email sent',
    failed: 'Email failed',
  }[status];
}

function deliveryMessage(errorCode: string | null): string {
  if (errorCode === 'configuration_missing') return 'Email delivery is not configured yet.';
  if (errorCode === 'provider_rejected') return 'The email provider rejected the message.';
  if (errorCode === 'provider_unavailable') return 'The email provider could not be reached.';
  return 'Email delivery could not be confirmed.';
}

function openInvitationDrawer(): void {
  createdInvitation.value = null;
  submissionError.value = null;
  drawerOpen.value = true;
}

function closeInvitationDrawer(): void {
  drawerOpen.value = false;
  createdInvitation.value = null;
  submissionError.value = null;
  resetForm({ values: { email: '', role_code: 'school_scheduler' } });
}

function openMemberDrawer(member: SchoolMemberDto): void {
  editingMember.value = member;
  memberSubmissionError.value = null;
  resetMemberForm({ values: { role_codes: [...member.role_codes], status: member.status } });
  memberDrawerOpen.value = true;
}

function closeMemberDrawer(): void {
  if (memberSubmitting.value) return;
  memberDrawerOpen.value = false;
  editingMember.value = null;
  memberSubmissionError.value = null;
}

const saveMember = handleMemberSubmit(async (values) => {
  if (!schoolUuid.value || !editingMember.value) return;
  memberSubmissionError.value = null;
  try {
    await updateMember(schoolUuid.value, editingMember.value.membership_uuid, values);
    memberDrawerOpen.value = false;
    editingMember.value = null;
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ['school-members', schoolUuid.value] }),
      queryClient.invalidateQueries({ queryKey: ['my-schools'] }),
    ]);
  } catch (error) {
    memberSubmissionError.value =
      error instanceof Error ? error.message : 'The member could not be updated.';
  }
});
</script>

<template>
  <section aria-labelledby="members-title">
    <div class="flex flex-col gap-5 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Administration</p>
        <h1
          id="members-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          Members and invitations
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Send a secure, single-use invitation by email. A manual claim code remains available if
          delivery cannot be confirmed.
        </p>
      </div>
      <BaseButton @click="openInvitationDrawer"><MailPlus :size="17" />Invite member</BaseButton>
    </div>

    <div class="mt-8 space-y-8">
      <div>
        <div class="mb-3 flex items-center gap-2">
          <ShieldCheck :size="18" class="text-brand-700 dark:text-brand-300" />
          <h2 class="text-lg font-bold text-slate-950 dark:text-white">School members</h2>
        </div>
        <div
          v-if="members.isLoading.value"
          class="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
        >
          Loading members…
        </div>
        <div
          v-else-if="members.error.value"
          class="rounded-2xl border border-red-200 bg-red-50 p-5 text-sm text-red-700"
          role="alert"
        >
          {{ members.error.value.message }}
        </div>
        <DataTable
          v-else-if="members.data.value?.length"
          caption="School members"
          :columns="memberColumns"
          :total-label="`${members.data.value.length} member${members.data.value.length === 1 ? '' : 's'}`"
        >
          <tr v-for="member in members.data.value" :key="member.membership_uuid">
            <td class="px-5 py-4 font-semibold text-slate-950 dark:text-white">
              <span class="inline-flex items-center gap-2">
                {{ member.display_name }}
                <StatusBadge v-if="member.is_current_user" tone="neutral">You</StatusBadge>
              </span>
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">{{ member.email }}</td>
            <td class="px-5 py-4">
              <div class="flex flex-wrap gap-1.5">
                <StatusBadge v-for="role in member.role_codes" :key="role" tone="neutral">
                  {{ roleLabel(role) }}
                </StatusBadge>
              </div>
            </td>
            <td class="px-5 py-4">
              <StatusBadge :tone="member.status === 'active' ? 'success' : 'warning'">
                {{ member.status }}
              </StatusBadge>
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu
                v-if="!member.is_current_user"
                :label="`Actions for ${member.display_name}`"
              >
                <TableActionMenuItem
                  label="Edit access"
                  :icon="Pencil"
                  @select="openMemberDrawer(member)"
                />
              </TableActionMenu>
              <span
                v-else
                class="text-slate-400"
                title="Another administrator must change your access"
                >—</span
              >
            </td>
          </tr>
        </DataTable>
        <EmptyState
          v-else
          title="No active members"
          description="Invite a school administrator, principal, scheduler, teacher, or viewer."
        />
      </div>

      <div>
        <div class="mb-3 flex items-center gap-2">
          <Users :size="18" class="text-brand-700 dark:text-brand-300" />
          <h2 class="text-lg font-bold text-slate-950 dark:text-white">Invitation history</h2>
        </div>
        <div
          v-if="invitations.isLoading.value"
          class="rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
        >
          Loading invitations…
        </div>
        <div
          v-else-if="invitations.error.value"
          class="rounded-2xl bg-red-50 p-5 text-sm text-red-700"
          role="alert"
        >
          {{ invitations.error.value.message }}
        </div>
        <DataTable
          v-else-if="invitations.data.value?.length"
          caption="Invitation history"
          :columns="invitationColumns"
          :total-label="`${invitations.data.value.length} invitation${invitations.data.value.length === 1 ? '' : 's'}`"
        >
          <tr v-for="invitation in invitations.data.value" :key="invitation.invitation_uuid">
            <td class="px-5 py-4 font-semibold text-slate-900 dark:text-white">
              {{ invitation.email }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ roleLabel(invitation.role_code) }}
            </td>
            <td class="px-5 py-4 text-slate-600 dark:text-slate-300">
              {{ new Date(invitation.expires_at).toLocaleDateString() }}
            </td>
            <td class="px-5 py-4">
              <StatusBadge
                :tone="
                  invitation.delivery_status === 'sent'
                    ? 'success'
                    : invitation.delivery_status === 'failed'
                      ? 'danger'
                      : 'neutral'
                "
              >
                {{ deliveryLabel(invitation.delivery_status) }}
              </StatusBadge>
            </td>
            <td class="px-5 py-4">
              <StatusBadge
                :tone="
                  invitation.status === 'pending'
                    ? 'warning'
                    : invitation.status === 'accepted'
                      ? 'success'
                      : 'neutral'
                "
              >
                {{ invitation.status }}
              </StatusBadge>
            </td>
            <td class="px-5 py-4 text-right">
              <TableActionMenu
                v-if="invitation.status === 'pending'"
                :label="`Actions for ${invitation.email}`"
              >
                <TableActionMenuItem
                  label="Revoke"
                  :icon="RotateCcw"
                  tone="danger"
                  :disabled="revokeMutation.isPending.value"
                  @select="revokeMutation.mutate(invitation.invitation_uuid)"
                />
              </TableActionMenu>
              <span v-else class="text-slate-400">—</span>
            </td>
          </tr>
        </DataTable>
        <EmptyState
          v-else
          title="No invitation history"
          description="Create an invitation for a school administrator, principal, scheduler, teacher, or read-only viewer."
        />
      </div>
    </div>

    <FormDrawer
      :open="drawerOpen"
      title="Invite a member"
      description="Email a single-use invitation that expires after seven days."
      :close-disabled="isSubmitting"
      @close="closeInvitationDrawer"
    >
      <form class="space-y-5" @submit="createInvitation">
        <label class="block">
          <span class="form-label">Email address</span>
          <input
            v-model="email"
            type="email"
            autocomplete="email"
            class="form-input"
            :aria-invalid="Boolean(errors.email)"
          />
          <span v-if="errors.email" class="form-error">{{ errors.email }}</span>
        </label>
        <label class="block">
          <span class="form-label">Role</span>
          <select v-model="roleCode" class="form-input" :aria-invalid="Boolean(errors.role_code)">
            <option value="school_administrator">School administrator</option>
            <option value="principal">Principal</option>
            <option value="school_scheduler">School scheduler</option>
            <option value="department_head">Department head</option>
            <option value="teacher">Teacher</option>
            <option value="viewer">Viewer</option>
          </select>
          <span v-if="errors.role_code" class="form-error">{{ errors.role_code }}</span>
        </label>
        <p
          v-if="submissionError"
          class="rounded-lg bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          {{ submissionError }}
        </p>
        <BaseButton type="submit" class="w-full" :disabled="!schoolUuid || isSubmitting">
          {{ isSubmitting ? 'Creating and sending…' : 'Create and email invitation' }}
        </BaseButton>

        <div
          v-if="createdInvitation"
          class="rounded-xl border p-4"
          :class="
            createdInvitation.delivery_status === 'sent'
              ? 'border-emerald-200 bg-emerald-50 text-emerald-950 dark:border-emerald-900 dark:bg-emerald-950/45 dark:text-emerald-100'
              : 'border-amber-200 bg-amber-50 text-amber-950 dark:border-amber-900 dark:bg-amber-950/45 dark:text-amber-100'
          "
          role="status"
        >
          <p class="text-sm font-bold">
            {{
              createdInvitation.delivery_status === 'sent'
                ? `Invitation emailed to ${createdInvitation.email}`
                : `Invitation created for ${createdInvitation.email}`
            }}
          </p>
          <template v-if="createdInvitation.delivery_status !== 'sent'">
            <p class="mt-2 text-sm">
              {{ deliveryMessage(createdInvitation.delivery_error_code) }} Share this code through
              an approved channel:
            </p>
            <code
              class="mt-3 block break-all rounded-lg bg-white px-3 py-2 text-sm dark:bg-slate-950"
              >{{ createdInvitation.claim_code }}</code
            >
            <button
              type="button"
              class="mt-3 inline-flex items-center gap-2 text-sm font-bold text-amber-900 dark:text-amber-200"
              @click="copyClaimCode"
            >
              <Check v-if="copied" :size="16" /><Clipboard v-else :size="16" />{{
                copied ? 'Copied' : 'Copy code'
              }}
            </button>
          </template>
        </div>
      </form>
    </FormDrawer>

    <FormDrawer
      :open="memberDrawerOpen"
      :title="editingMember ? `Manage ${editingMember.display_name}` : 'Manage member'"
      :description="editingMember?.email"
      :close-disabled="memberSubmitting"
      @close="closeMemberDrawer"
    >
      <form id="member-lifecycle-form" class="space-y-6" @submit="saveMember">
        <fieldset>
          <legend class="form-label">School roles</legend>
          <div
            class="form-control-frame mt-2 space-y-2 rounded-xl border p-3"
            :aria-invalid="Boolean(memberErrors.role_codes)"
            :class="memberErrors.role_codes ? 'border-red-500 ring-1 ring-red-500' : ''"
          >
            <label
              v-for="role in roleOptions"
              :key="role.value"
              class="flex cursor-pointer items-center gap-3 rounded-lg px-2 py-2 hover:bg-slate-50 dark:hover:bg-slate-900"
            >
              <input
                v-model="memberRoleCodes"
                type="checkbox"
                :value="role.value"
                class="size-4 rounded border-slate-300 text-brand-700 focus:ring-brand-600"
                :aria-invalid="Boolean(memberErrors.role_codes)"
              />
              <span class="text-sm font-normal text-slate-800 dark:text-slate-200">
                {{ role.label }}
              </span>
            </label>
          </div>
          <p v-if="memberErrors.role_codes" class="form-error">
            {{ memberErrors.role_codes }}
          </p>
        </fieldset>

        <label class="block">
          <span class="form-label">Access status</span>
          <select
            v-model="memberStatus"
            class="form-input"
            :aria-invalid="Boolean(memberErrors.status)"
          >
            <option value="active">Active</option>
            <option value="suspended">Suspended</option>
          </select>
          <span v-if="memberErrors.status" class="form-error">{{ memberErrors.status }}</span>
          <span class="mt-1.5 block text-xs leading-5 text-slate-500">
            Suspended members lose access immediately but retain their role configuration for later
            reactivation.
          </span>
        </label>

        <p
          v-if="memberSubmissionError"
          class="rounded-lg border border-red-200 bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          {{ memberSubmissionError }}
        </p>
      </form>
      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton variant="secondary" :disabled="memberSubmitting" @click="closeMemberDrawer">
            Cancel
          </BaseButton>
          <BaseButton type="submit" form="member-lifecycle-form" :disabled="memberSubmitting">
            {{ memberSubmitting ? 'Updating…' : 'Update' }}
          </BaseButton>
        </div>
      </template>
    </FormDrawer>
  </section>
</template>
