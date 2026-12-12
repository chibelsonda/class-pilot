<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { RouterLink, useRoute, useRouter } from 'vue-router';
import { ErrorMessage, Form } from 'vee-validate';
import { CheckCircle2, GraduationCap, KeyRound, LoaderCircle } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import PasswordField from '../components/PasswordField.vue';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { updatePasswordSchema } from '../schemas/auth';
import { useAuthStore } from '../stores/auth';

const route = useRoute();
const router = useRouter();
const auth = useAuthStore();
const resetToken = ref<string | null>(null);
const tokenError = ref(false);
const submissionError = ref<string | null>(null);
const success = ref(false);

onMounted(async () => {
  const token = route.query.token;
  resetToken.value = typeof token === 'string' && token.length > 0 ? token : null;
  tokenError.value = resetToken.value === null;
  if (typeof token === 'string') {
    const nextQuery = { ...route.query };
    delete nextQuery.token;
    await router.replace({ query: nextQuery });
  }
});

async function submit(values: Record<string, unknown>): Promise<void> {
  submissionError.value = null;
  if (!resetToken.value) {
    tokenError.value = true;
    return;
  }
  try {
    const input = updatePasswordSchema.parse(values);
    await auth.updatePassword(resetToken.value, input.password, input.password_confirmation);
    resetToken.value = null;
    success.value = true;
    await router.replace({ name: 'auth', query: { reset: 'success' } });
  } catch {
    submissionError.value =
      'This password reset link is invalid or expired. Request a new link and try again.';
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
          Choose a new password
        </h2>
        <p class="mt-3 text-base leading-7 text-slate-600 dark:text-slate-400">
          Use at least eight characters for your new password.
        </p>

        <div
          v-if="tokenError"
          class="mt-8 rounded-lg bg-red-50 p-4 text-sm text-red-700"
          role="alert"
        >
          This password reset link is invalid or expired. Request a new link and try again.
        </div>
        <div
          v-else-if="success"
          class="mt-8 flex gap-3 rounded-lg bg-emerald-50 p-4 text-sm text-emerald-800"
          role="status"
        >
          <CheckCircle2 :size="18" class="shrink-0" aria-hidden="true" /> Your password has been
          reset.
        </div>
        <Form
          v-else
          v-slot="{ isSubmitting, errors }"
          :validation-schema="toTypedSchema(updatePasswordSchema)"
          :initial-values="{ password: '', password_confirmation: '' }"
          class="mt-8 space-y-5"
          @submit="submit"
        >
          <div>
            <label
              for="reset-password"
              class="text-sm font-normal text-slate-700 dark:text-slate-300"
              >New password</label
            >
            <PasswordField
              id="reset-password"
              name="password"
              autocomplete="new-password"
              :invalid="Boolean(errors.password)"
              :described-by="errors.password ? 'reset-password-error' : undefined"
            />
            <ErrorMessage id="reset-password-error" name="password" class="form-error" />
          </div>
          <div>
            <label
              for="reset-password-confirmation"
              class="text-sm font-normal text-slate-700 dark:text-slate-300"
              >Confirm password</label
            >
            <PasswordField
              id="reset-password-confirmation"
              name="password_confirmation"
              autocomplete="new-password"
              label="password confirmation"
              :invalid="Boolean(errors.password_confirmation)"
              :described-by="
                errors.password_confirmation ? 'reset-password-confirmation-error' : undefined
              "
            />
            <ErrorMessage
              id="reset-password-confirmation-error"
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
          <BaseButton
            type="submit"
            class="w-full"
            :disabled="isSubmitting"
            :aria-busy="isSubmitting"
          >
            <LoaderCircle v-if="isSubmitting" :size="17" class="animate-spin" aria-hidden="true" />
            <KeyRound v-else :size="17" aria-hidden="true" />
            <span aria-live="polite">{{
              isSubmitting ? 'Updating password…' : 'Reset password'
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
