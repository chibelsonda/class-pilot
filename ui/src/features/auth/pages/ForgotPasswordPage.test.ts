import { mount } from '@vue/test-utils';
import { createMemoryHistory, createRouter } from 'vue-router';
import { describe, expect, it, vi } from 'vitest';
import ForgotPasswordPage from './ForgotPasswordPage.vue';

const mocks = vi.hoisted(() => ({ requestPasswordReset: vi.fn() }));

vi.mock('../stores/auth', () => ({
  useAuthStore: () => mocks,
}));

describe('ForgotPasswordPage', () => {
  async function mountPage() {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/forgot-password', component: ForgotPasswordPage },
        { path: '/auth', component: { template: '<div />' } },
      ],
    });
    await router.push('/forgot-password');
    await router.isReady();
    return mount(ForgotPasswordPage, { global: { plugins: [router] } });
  }

  it('shows accessible email validation', async () => {
    mocks.requestPasswordReset.mockReset();
    const wrapper = await mountPage();

    await wrapper.get('form').trigger('submit.prevent');
    await vi.waitFor(() => expect(wrapper.find('#forgot-email-error').exists()).toBe(true));
    expect(wrapper.get('#forgot-email-error').text()).toBe('Email address is required');
    expect(wrapper.get('input[name="email"]').attributes()).toMatchObject({
      'aria-invalid': 'true',
      'aria-describedby': 'forgot-email-error',
    });

    wrapper.unmount();
  });

  it('keeps the submit action disabled while the request is pending', async () => {
    mocks.requestPasswordReset
      .mockReset()
      .mockImplementation(() => new Promise<void>(() => undefined));
    const wrapper = await mountPage();

    await wrapper.get('input[name="email"]').setValue('teacher@example.test');
    await wrapper.get('form').trigger('submit.prevent');
    await vi.waitFor(() =>
      expect(mocks.requestPasswordReset).toHaveBeenCalledWith('teacher@example.test'),
    );
    expect(wrapper.get('button[type="submit"]').attributes('disabled')).toBe('');
    expect(wrapper.get('button[type="submit"]').attributes('aria-busy')).toBe('true');
    wrapper.unmount();
  });

  it('shows the same generic confirmation after the request resolves', async () => {
    mocks.requestPasswordReset.mockReset().mockResolvedValue(undefined);
    const wrapper = await mountPage();

    await wrapper.get('input[name="email"]').setValue('unknown@example.test');
    await wrapper.get('form').trigger('submit.prevent');
    await vi.waitFor(() => expect(wrapper.find('[role="status"]').exists()).toBe(true));

    expect(wrapper.get('[role="status"]').text()).toContain('If an account exists');
    wrapper.unmount();
  });
});
