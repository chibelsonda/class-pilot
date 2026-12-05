<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { ErrorMessage, Field, Form } from 'vee-validate';
import { GraduationCap, KeyRound, LoaderCircle, LogIn, MailCheck, UserPlus } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useAuthStore } from '../stores/auth';
import {
  resetPasswordSchema,
  signInSchema,
  signUpSchema,
  updatePasswordSchema,
} from '../schemas/auth';
import { useContextStore } from '@/features/settings/stores/context';
import { safeInternalRedirect } from '../lib/redirect';
import PasswordField from '../components/PasswordField.vue';

type Mode = 'sign-in' | 'sign-up' | 'forgot' | 'recovery';

const router = useRouter();
const route = useRoute();
const auth = useAuthStore();
const context = useContextStore();
const mode = ref<Mode>(auth.authEvent === 'PASSWORD_RECOVERY' ? 'recovery' : 'sign-in');
const submissionError = ref<string | null>(null);
const notice = ref<string | null>(null);
const canRecoverPassword = false;

watch(
  () => auth.authEvent,
  (event) => {
    if (event === 'PASSWORD_RECOVERY') mode.value = 'recovery';
  },
);

const schema = computed(() => {
  if (mode.value === 'sign-up') return toTypedSchema(signUpSchema);
  if (mode.value === 'forgot') return toTypedSchema(resetPasswordSchema);
  if (mode.value === 'recovery') return toTypedSchema(updatePasswordSchema);
  return toTypedSchema(signInSchema);
});

const initialValues = computed<Record<string, string>>(() => {
  if (mode.value === 'sign-up') return { display_name: '', email: '', password: '' };
  if (mode.value === 'forgot') return { email: '' };
  if (mode.value === 'recovery') return { password: '', password_confirmation: '' };
  return { email: '', password: '' };
});

const title = computed(() => {
  if (mode.value === 'sign-up') return 'Create your account';
  if (mode.value === 'forgot') return 'Reset your password';
  if (mode.value === 'recovery') return 'Choose a new password';
  return 'Welcome back';
});

const submitCopy = computed(() => {
  if (mode.value === 'sign-up') return { idle: 'Create account', busy: 'Creating account…' };
  if (mode.value === 'forgot') return { idle: 'Send reset link', busy: 'Sending reset link…' };
  if (mode.value === 'recovery') return { idle: 'Update password', busy: 'Updating password…' };
  return { idle: 'Sign in', busy: 'Signing in…' };
});

function setMode(next: Mode): void {
  submissionError.value = null;
  notice.value = null;
  mode.value = next;
}

async function finishAuthentication(): Promise<void> {
  await context.loadSchools();
  const requestedPath = safeInternalRedirect(route.query.redirect);
  if (requestedPath) {
    await router.replace(requestedPath);
    return;
  }
  await router.replace(context.schools.length ? { name: 'dashboard' } : { name: 'onboarding' });
}

async function submit(values: Record<string, unknown>): Promise<void> {
  submissionError.value = null;
  notice.value = null;
  try {
    if (mode.value === 'sign-in') {
      const input = signInSchema.parse(values);
      await auth.signIn(input.email, input.password);
      await finishAuthentication();
    } else if (mode.value === 'sign-up') {
      const input = signUpSchema.parse(values);
      const hasSession = await auth.signUp(
        input.email,
        input.password,
        input.display_name,
        safeInternalRedirect(route.query.redirect),
      );
      if (hasSession) await finishAuthentication();
      else {
        notice.value = 'Check your email to confirm your account, then sign in.';
        mode.value = 'sign-in';
      }
    } else if (mode.value === 'forgot') {
      const input = resetPasswordSchema.parse(values);
      await auth.requestPasswordReset(input.email);
      notice.value = 'If that account exists, a password-reset link has been sent.';
    } else {
      const input = updatePasswordSchema.parse(values);
      await auth.updatePassword(input.password);
      await finishAuthentication();
    }
  } catch (error) {
    submissionError.value = error instanceof Error ? error.message : 'Authentication failed.';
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
          {{ title }}
        </h2>
        <p class="mt-3 text-base leading-7 text-slate-600 dark:text-slate-400">
          <template v-if="mode === 'sign-up'"
            >Start with your account, then set up your first school.</template
          >
          <template v-else-if="mode === 'forgot'"
            >We’ll send a secure recovery link to your email.</template
          >
          <template v-else-if="mode === 'recovery'"
            >Use at least eight characters for your new password.</template
          >
          <template v-else>Sign in to your authorized school workspaces.</template>
        </p>

        <Form
          :key="mode"
          v-slot="{ isSubmitting, errors }"
          :validation-schema="schema"
          :initial-values="initialValues"
          class="mt-8 space-y-5"
          @submit="submit"
        >
          <label v-if="mode === 'sign-up'" class="block">
            <span class="text-sm font-normal text-slate-700 dark:text-slate-300">Your name</span>
            <Field
              name="display_name"
              autocomplete="name"
              class="form-input"
              :aria-invalid="Boolean(errors.display_name)"
              :aria-describedby="errors.display_name ? 'display-name-error' : undefined"
            />
            <ErrorMessage id="display-name-error" name="display_name" class="form-error" />
          </label>
          <label v-if="mode !== 'recovery'" class="block">
            <span class="text-sm font-normal text-slate-700 dark:text-slate-300"
              >Email address</span
            >
            <Field
              name="email"
              type="email"
              autocomplete="email"
              class="form-input"
              :aria-invalid="Boolean(errors.email)"
              :aria-describedby="errors.email ? 'email-error' : undefined"
            />
            <ErrorMessage id="email-error" name="email" class="form-error" />
          </label>
          <div v-if="mode === 'sign-in' || mode === 'sign-up' || mode === 'recovery'" class="block">
            <label
              for="auth-password"
              class="text-sm font-normal text-slate-700 dark:text-slate-300"
              >Password</label
            >
            <PasswordField
              id="auth-password"
              name="password"
              :autocomplete="mode === 'sign-in' ? 'current-password' : 'new-password'"
              :invalid="Boolean(errors.password)"
              :described-by="errors.password ? 'password-error' : undefined"
            />
            <ErrorMessage id="password-error" name="password" class="form-error" />
          </div>
          <div v-if="mode === 'recovery'" class="block">
            <label
              for="auth-password-confirmation"
              class="text-sm font-normal text-slate-700 dark:text-slate-300"
              >Confirm password</label
            >
            <PasswordField
              id="auth-password-confirmation"
              name="password_confirmation"
              autocomplete="new-password"
              label="password confirmation"
              :invalid="Boolean(errors.password_confirmation)"
              :described-by="
                errors.password_confirmation ? 'password-confirmation-error' : undefined
              "
            />
            <ErrorMessage
              id="password-confirmation-error"
              name="password_confirmation"
              class="form-error"
            />
          </div>

          <div
            v-if="submissionError"
            class="rounded-lg bg-red-50 p-3 text-sm text-red-700"
            role="alert"
          >
            {{ submissionError }}
          </div>
          <div
            v-if="notice"
            class="flex gap-2 rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800"
            role="status"
          >
            <MailCheck :size="18" class="shrink-0" />{{ notice }}
          </div>

          <BaseButton
            type="submit"
            class="w-full"
            :disabled="isSubmitting"
            :aria-busy="isSubmitting"
          >
            <LoaderCircle v-if="isSubmitting" :size="17" class="animate-spin" aria-hidden="true" />
            <KeyRound
              v-else-if="mode === 'forgot' || mode === 'recovery'"
              :size="17"
              aria-hidden="true"
            />
            <UserPlus v-else-if="mode === 'sign-up'" :size="17" aria-hidden="true" />
            <LogIn v-else :size="17" aria-hidden="true" />
            <span aria-live="polite">{{ isSubmitting ? submitCopy.busy : submitCopy.idle }}</span>
          </BaseButton>
        </Form>

        <div class="mt-6 flex flex-wrap items-center justify-between gap-3 text-sm">
          <button
            v-if="mode === 'sign-in' && canRecoverPassword"
            class="font-semibold text-brand-700 hover:text-brand-900 dark:text-brand-400"
            @click="setMode('forgot')"
          >
            Forgot password?
          </button>
          <button
            v-if="mode === 'sign-in'"
            class="font-semibold text-brand-700 hover:text-brand-900 dark:text-brand-400"
            @click="setMode('sign-up')"
          >
            Create an account
          </button>
          <button
            v-else
            class="font-semibold text-brand-700 hover:text-brand-900 dark:text-brand-400"
            @click="setMode('sign-in')"
          >
            Back to sign in
          </button>
        </div>
      </div>
    </section>
  </main>
</template>
