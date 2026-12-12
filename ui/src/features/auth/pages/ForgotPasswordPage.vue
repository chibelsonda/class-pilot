<script setup lang="ts">
import { ref } from 'vue';
import { RouterLink } from 'vue-router';
import { ErrorMessage, Field, Form } from 'vee-validate';
import { GraduationCap, KeyRound, LoaderCircle } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { resetPasswordSchema } from '../schemas/auth';
import { useAuthStore } from '../stores/auth';

const auth = useAuthStore();
const submissionError = ref<string | null>(null);
const notice = ref<string | null>(null);

async function submit(values: Record<string, unknown>): Promise<void> {
  submissionError.value = null;
  try {
    const input = resetPasswordSchema.parse(values);
    await auth.requestPasswordReset(input.email);
    notice.value = 'If an account exists, a password reset link may be sent.';
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'The request could not be completed.';
  }
}
</script>

<template>
  <main class="grid min-h-screen lg:grid-cols-[1.05fr_0.95fr]">
    <section
      class="relative hidden overflow-hidden bg-brand-950 p-12 text-white lg:flex lg:flex-col lg:justify-between"
    >
      <div class="relative flex items-center gap-3">
        <span class="grid size-11 place-items-center rounded-2xl bg-white/10"
          ><GraduationCap
        /></span>
        <span class="text-xl font-extrabold tracking-tight">ClassPilot</span>
      </div>
      <div class="relative max-w-xl">
        <p class="text-sm font-normal uppercase tracking-[0.16em] text-brand-300">
          Schedule studio
        </p>
        <h1 class="mt-5 text-5xl font-extrabold leading-tight tracking-tight">
          Build a school week your community can trust.
        </h1>
        <p class="mt-6 text-lg leading-8 text-brand-100/80">
          Keep school resources tenant-scoped, validate conflicts independently, and collaborate
          from one scheduling workspace.
        </p>
      </div>
      <p class="relative text-sm text-brand-200/70">Designed for Philippine high schools.</p>
    </section>

    <section
      class="flex items-center justify-center bg-slate-50 px-5 py-10 dark:bg-slate-950 sm:px-8"
    >
      <div class="w-full max-w-md">
        <div class="mb-9 flex items-center gap-3 lg:hidden">
          <span class="grid size-10 place-items-center rounded-xl bg-brand-600 text-white"
            ><GraduationCap :size="21"
          /></span>
          <span class="text-xl font-extrabold text-slate-950 dark:text-white">ClassPilot</span>
        </div>
        <p class="text-sm font-normal text-brand-700 dark:text-brand-400">
          Secure workspace access
        </p>
        <h2 class="mt-2 text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white">
          Forgot your password?
        </h2>
        <p class="mt-3 text-base leading-7 text-slate-600 dark:text-slate-400">
          Enter your email and, if an account exists, we’ll send a secure recovery link.
        </p>

        <Form
          v-slot="{ isSubmitting, errors }"
          :validation-schema="toTypedSchema(resetPasswordSchema)"
          :initial-values="{ email: '' }"
          class="mt-8 space-y-5"
          @submit="submit"
        >
          <label class="block">
            <span class="text-sm font-normal text-slate-700 dark:text-slate-300"
              >Email address</span
            >
            <Field
              name="email"
              type="email"
              autocomplete="email"
              class="form-input"
              :aria-invalid="Boolean(errors.email)"
              :aria-describedby="errors.email ? 'forgot-email-error' : undefined"
            />
            <ErrorMessage id="forgot-email-error" name="email" class="form-error" />
          </label>
          <div
            v-if="submissionError"
            class="rounded-lg bg-red-50 p-3 text-sm text-red-700"
            role="alert"
          >
            {{ submissionError }}
          </div>
          <div
            v-if="notice"
            class="rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800"
            role="status"
          >
            {{ notice }}
          </div>
          <BaseButton
            type="submit"
            class="w-full"
            :disabled="isSubmitting"
            :aria-busy="isSubmitting"
          >
            <LoaderCircle v-if="isSubmitting" :size="17" class="animate-spin" aria-hidden="true" />
            <KeyRound v-else :size="17" aria-hidden="true" />
            <span aria-live="polite">{{
              isSubmitting ? 'Sending reset link…' : 'Send reset link'
            }}</span>
          </BaseButton>
        </Form>

        <div class="mt-6 text-sm">
          <RouterLink
            to="/auth"
            class="font-semibold text-brand-700 hover:text-brand-900 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 dark:text-brand-400 dark:hover:text-brand-300"
          >
            Back to sign in
          </RouterLink>
        </div>
      </div>
    </section>
  </main>
</template>
