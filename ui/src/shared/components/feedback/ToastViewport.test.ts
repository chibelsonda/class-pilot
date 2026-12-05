import { mount } from '@vue/test-utils';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { clearToasts, showToast } from '@/shared/composables/useToast';
import ToastViewport from './ToastViewport.vue';

afterEach(() => {
  clearToasts();
  vi.useRealTimers();
});

describe('ToastViewport', () => {
  it('renders polite success feedback above dialogs with dark-mode colors', async () => {
    vi.useFakeTimers();
    const wrapper = mount(ToastViewport);

    showToast({ message: 'Academic term updated.', tone: 'success' });
    await wrapper.vm.$nextTick();

    const status = wrapper.get('[role="status"]');
    expect(status.text()).toContain('Academic term updated.');
    expect(status.classes()).toContain('dark:bg-emerald-950');
    expect(wrapper.classes()).toContain('z-[70]');
    expect(wrapper.get('button').attributes('aria-label')).toContain('Academic term updated.');
  });

  it('announces danger feedback assertively and allows manual dismissal', async () => {
    vi.useFakeTimers();
    const wrapper = mount(ToastViewport);

    showToast({ message: 'Unable to save.', tone: 'danger' });
    await wrapper.vm.$nextTick();

    expect(wrapper.get('[role="alert"]').text()).toContain('Unable to save.');
    await wrapper.get('button').trigger('click');
    expect(wrapper.find('[role="alert"]').exists()).toBe(false);
  });
});
