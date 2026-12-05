<script setup lang="ts">
import { ref } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useForm } from 'vee-validate';
import { Building2, KeyRound, School } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { claimInvitationSchema, onboardingSchema } from '../schemas/onboarding';
import { claimSchoolInvitation, onboardSchool } from '../services/schoolsService';
import { useContextStore } from '@/features/settings/stores/context';
import { getAcademicCalendarDefaults } from '@/features/academic-periods/lib/calendarDefaults';

const router = useRouter();
const route = useRoute();
const context = useContextStore();
const activeTab = ref<'create' | 'join'>('create');
const submissionError = ref<string | null>(null);

const calendarDefaults = getAcademicCalendarDefaults();
const { defineField, errors, handleSubmit, isSubmitting } = useForm({
  validationSchema: toTypedSchema(onboardingSchema),
  initialValues: {
    name: '',
    school_code: '',
    school_year_name: calendarDefaults.schoolYearName,
    school_year_starts_on: calendarDefaults.schoolYearStartsOn,
    school_year_ends_on: calendarDefaults.schoolYearEndsOn,
    term_name: calendarDefaults.firstTermName,
    term_ends_on: calendarDefaults.firstTermEndsOn,
  },
});
const [name] = defineField('name');
const [schoolCode] = defineField('school_code');
const [schoolYearName] = defineField('school_year_name');
const [startsOn] = defineField('school_year_starts_on');
const [endsOn] = defineField('school_year_ends_on');
const [termName] = defineField('term_name');
const [termEndsOn] = defineField('term_ends_on');

const claimForm = useForm({ validationSchema: toTypedSchema(claimInvitationSchema) });
const [claimCode] = claimForm.defineField('claim_code');
const queryClaimCode = Array.isArray(route.query.claim_code)
  ? route.query.claim_code[0]
  : route.query.claim_code;
const fragmentClaimCode = new URLSearchParams(route.hash.replace(/^#/, '')).get('claim_code');
const linkedClaimCode = queryClaimCode ?? fragmentClaimCode;
const linkedInvitation = claimInvitationSchema.safeParse({ claim_code: linkedClaimCode });
if (linkedInvitation.success) {
  activeTab.value = 'join';
  claimForm.setFieldValue('claim_code', linkedInvitation.data.claim_code);
  // Remove the single-use code from the address bar after it has been captured by the form.
  void router.replace({ name: 'onboarding' });
}

const createSchool = handleSubmit(async (values) => {
  submissionError.value = null;
  try {
    const school = await onboardSchool(values);
    await context.loadSchools(school.school_uuid);
    await router.replace({ name: 'dashboard' });
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'School setup failed.';
  }
});

const joinSchool = claimForm.handleSubmit(async (values) => {
  submissionError.value = null;
  try {
    const school = await claimSchoolInvitation(values.claim_code);
    await context.loadSchools(school.school_uuid);
    await router.replace({ name: 'dashboard' });
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'Invitation could not be accepted.';
  }
});
</script>

<template>
  <main class="min-h-screen bg-slate-50 px-4 py-10 dark:bg-slate-950 sm:px-6">
    <div class="mx-auto max-w-3xl">
      <div class="text-center">
        <span class="mx-auto grid size-12 place-items-center rounded-2xl bg-brand-600 text-white"
          ><School :size="24"
        /></span>
        <p class="mt-5 text-sm font-normal text-brand-700 dark:text-brand-400">
          Workspace onboarding
        </p>
        <h1 class="mt-2 text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white">
          Set up your school context
        </h1>
        <p class="mx-auto mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Create a tenant with its first active school year and first active term, or join a school
          using an invitation code.
        </p>
      </div>

      <div
        class="mt-8 flex rounded-xl bg-slate-200/70 p-1 dark:bg-slate-800"
        role="tablist"
        aria-label="Onboarding method"
      >
        <button
          class="flex-1 rounded-lg px-4 py-2.5 text-sm font-bold"
          :class="
            activeTab === 'create'
              ? 'bg-white text-slate-950 shadow-sm dark:bg-slate-900 dark:text-white'
              : 'text-slate-600 dark:text-slate-300'
          "
          role="tab"
          :aria-selected="activeTab === 'create'"
          @click="activeTab = 'create'"
        >
          Create a school
        </button>
        <button
          class="flex-1 rounded-lg px-4 py-2.5 text-sm font-bold"
          :class="
            activeTab === 'join'
              ? 'bg-white text-slate-950 shadow-sm dark:bg-slate-900 dark:text-white'
              : 'text-slate-600 dark:text-slate-300'
          "
          role="tab"
          :aria-selected="activeTab === 'join'"
          @click="activeTab = 'join'"
        >
          Join with a code
        </button>
      </div>

      <form
        v-if="activeTab === 'create'"
        class="mt-6 rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900 sm:p-8"
        @submit="createSchool"
      >
        <div class="flex items-center gap-3">
          <Building2
            :size="20"
            class="shrink-0 text-brand-700 dark:text-brand-300"
            aria-hidden="true"
          />
          <div>
            <h2 class="font-bold text-slate-950 dark:text-white">School details</h2>
            <p class="text-sm text-slate-500">
              You will be assigned the school administrator role.
            </p>
          </div>
        </div>
        <div class="mt-6 grid gap-5 sm:grid-cols-2">
          <label class="block sm:col-span-2"
            ><span class="form-label">School name</span
            ><input
              v-model="name"
              autocomplete="organization"
              class="form-input"
              :aria-invalid="Boolean(errors.name)"
            /><span v-if="errors.name" class="form-error">{{ errors.name }}</span></label
          >
          <label class="block"
            ><span class="form-label"
              >School code <span class="font-normal text-slate-400">(optional)</span></span
            ><input
              v-model="schoolCode"
              class="form-input"
              :aria-invalid="Boolean(errors.school_code)"
            /><span v-if="errors.school_code" class="form-error">{{
              errors.school_code
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">School year</span
            ><input
              v-model="schoolYearName"
              class="form-input"
              :aria-invalid="Boolean(errors.school_year_name)"
            /><span v-if="errors.school_year_name" class="form-error">{{
              errors.school_year_name
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">School year starts</span
            ><input
              v-model="startsOn"
              type="date"
              class="form-input"
              :aria-invalid="Boolean(errors.school_year_starts_on)"
            /><span v-if="errors.school_year_starts_on" class="form-error">{{
              errors.school_year_starts_on
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">School year ends</span
            ><input
              v-model="endsOn"
              type="date"
              class="form-input"
              :aria-invalid="Boolean(errors.school_year_ends_on)"
            /><span v-if="errors.school_year_ends_on" class="form-error">{{
              errors.school_year_ends_on
            }}</span></label
          >
          <label class="block"
            ><span class="form-label">First term name</span
            ><input
              v-model="termName"
              class="form-input"
              :aria-invalid="Boolean(errors.term_name)"
            /><span v-if="errors.term_name" class="form-error">{{ errors.term_name }}</span></label
          >
          <label class="block"
            ><span class="form-label">First term ends</span
            ><input
              v-model="termEndsOn"
              type="date"
              class="form-input"
              :aria-invalid="Boolean(errors.term_ends_on)"
            /><span v-if="errors.term_ends_on" class="form-error">{{
              errors.term_ends_on
            }}</span></label
          >
        </div>
        <div
          v-if="submissionError"
          class="mt-5 rounded-lg bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          {{ submissionError }}
        </div>
        <BaseButton type="submit" class="mt-6 w-full" :disabled="isSubmitting">{{
          isSubmitting ? 'Creating school…' : 'Create school workspace'
        }}</BaseButton>
      </form>

      <form
        v-else
        class="mt-6 rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900 sm:p-8"
        @submit="joinSchool"
      >
        <div class="flex items-center gap-3">
          <KeyRound
            :size="20"
            class="shrink-0 text-brand-700 dark:text-brand-300"
            aria-hidden="true"
          />
          <div>
            <h2 class="font-bold text-slate-950 dark:text-white">Invitation code</h2>
            <p class="text-sm text-slate-500">
              Sign in with the same email address that was invited.
            </p>
          </div>
        </div>
        <label class="mt-6 block"
          ><span class="form-label">48-character code</span
          ><input
            v-model="claimCode"
            autocomplete="one-time-code"
            class="form-input font-mono"
            :aria-invalid="Boolean(claimForm.errors.value.claim_code)"
          /><span v-if="claimForm.errors.value.claim_code" class="form-error">{{
            claimForm.errors.value.claim_code
          }}</span></label
        >
        <div
          v-if="submissionError"
          class="mt-5 rounded-lg bg-red-50 p-3 text-sm text-red-700"
          role="alert"
        >
          {{ submissionError }}
        </div>
        <BaseButton type="submit" class="mt-6 w-full" :disabled="claimForm.isSubmitting.value">{{
          claimForm.isSubmitting.value ? 'Joining school…' : 'Accept invitation'
        }}</BaseButton>
      </form>
    </div>
  </main>
</template>
