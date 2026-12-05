import { flushPromises, mount } from '@vue/test-utils';
import { createPinia } from 'pinia';
import { createMemoryHistory, createRouter } from 'vue-router';
import { describe, expect, it, vi } from 'vitest';
import { useAuthStore } from '../stores/auth';
import AuthPage from './AuthPage.vue';

async function mountAuthPage() {
  const pinia = createPinia();
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/auth', component: AuthPage }],
  });
  await router.push('/auth');
  await router.isReady();

  return {
    auth: useAuthStore(pinia),
    wrapper: mount(AuthPage, {
      global: { plugins: [pinia, router] },
    }),
  };
}

describe('AuthPage', () => {
  it('shows accessible required-field messages when sign-in is submitted untouched', async () => {
    const { wrapper } = await mountAuthPage();

    await wrapper.get('form').trigger('submit');
    await flushPromises();
    await vi.waitFor(() => expect(wrapper.find('#email-error').exists()).toBe(true));

    expect(wrapper.get('#email-error').text()).toBe('Email address is required');
    expect(wrapper.get('#password-error').text()).toBe('Password is required');
    expect(wrapper.get('input[name="email"]').attributes()).toMatchObject({
      'aria-describedby': 'email-error',
      'aria-invalid': 'true',
    });
    expect(wrapper.get('input[name="password"]').attributes()).toMatchObject({
      'aria-describedby': 'password-error',
      'aria-invalid': 'true',
    });
    expect(wrapper.text()).not.toContain('Invalid input');
    expect(wrapper.text()).not.toContain('Forgot password?');

    wrapper.unmount();
  });

  it('shows a sign-in progress indicator while authentication is pending', async () => {
    const { auth, wrapper } = await mountAuthPage();
    auth.signIn = vi.fn(() => new Promise<void>(() => undefined));

    await wrapper.get('input[name="email"]').setValue('teacher@example.test');
    await wrapper.get('input[name="password"]').setValue('existing-password');
    await wrapper.get('form').trigger('submit');
    await vi.waitFor(() => expect(wrapper.get('button[type="submit"]').text()).toBe('Signing in…'));

    expect(wrapper.get('button[type="submit"]').attributes()).toMatchObject({
      'aria-busy': 'true',
      disabled: '',
    });
    expect(wrapper.find('button[type="submit"] .animate-spin').exists()).toBe(true);

    wrapper.unmount();
  });

  it('uses an action-specific progress indicator for account creation', async () => {
    const signUpPage = await mountAuthPage();
    signUpPage.auth.signUp = vi.fn(() => new Promise<boolean>(() => undefined));
    const createAccountButton = signUpPage.wrapper
      .findAll('button')
      .find((button) => button.text() === 'Create an account');
    if (!createAccountButton) throw new Error('Create account mode control was not found.');
    await createAccountButton.trigger('click');
    await signUpPage.wrapper.get('input[name="display_name"]').setValue('Test Teacher');
    await signUpPage.wrapper.get('input[name="email"]').setValue('teacher@example.test');
    await signUpPage.wrapper.get('input[name="password"]').setValue('new-password');
    await signUpPage.wrapper.get('form').trigger('submit');
    await vi.waitFor(() =>
      expect(signUpPage.wrapper.get('button[type="submit"]').text()).toBe('Creating account…'),
    );
    expect(signUpPage.wrapper.find('button[type="submit"] .animate-spin').exists()).toBe(true);
    signUpPage.wrapper.unmount();
  });
});
