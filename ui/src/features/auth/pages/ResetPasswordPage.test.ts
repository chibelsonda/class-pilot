import { flushPromises, mount } from '@vue/test-utils';
import { createMemoryHistory, createRouter } from 'vue-router';
import { describe, expect, it, vi } from 'vitest';
import ResetPasswordPage from './ResetPasswordPage.vue';

const mocks = vi.hoisted(() => ({ updatePassword: vi.fn() }));

vi.mock('../stores/auth', () => ({
  useAuthStore: () => mocks,
}));

describe('ResetPasswordPage', () => {
  it('shows a generic invalid-link state when the URL has no token', async () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [{ path: '/reset-password', name: 'reset-password', component: ResetPasswordPage }],
    });
    await router.push('/reset-password');
    await router.isReady();
    const wrapper = mount(ResetPasswordPage, { global: { plugins: [router] } });
    await flushPromises();

    expect(wrapper.get('[role="alert"]').text()).toContain('invalid or expired');
    expect(wrapper.text()).toContain('Build a school week your community can trust.');
    expect(wrapper.get('a').text()).toContain('Back to sign in');
    expect(wrapper.find('input[name="password"]').exists()).toBe(false);
    wrapper.unmount();
  });
});
