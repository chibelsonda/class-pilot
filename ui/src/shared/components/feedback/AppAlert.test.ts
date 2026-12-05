import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import AppAlert from './AppAlert.vue';

describe('AppAlert', () => {
  it('renders success feedback as a polite status', () => {
    const wrapper = mount(AppAlert, {
      props: { tone: 'success', title: 'Saved' },
      slots: { default: 'Academic term updated.' },
    });

    const alert = wrapper.get('[data-app-alert]');

    expect(alert.attributes('role')).toBe('status');
    expect(alert.attributes('aria-atomic')).toBe('true');
    expect(alert.attributes()).toHaveProperty('data-app-alert');
    expect(alert.attributes('data-tone')).toBe('success');
    expect(wrapper.text()).toContain('Saved');
    expect(wrapper.text()).toContain('Academic term updated.');
  });

  it('renders danger feedback as an assertive alert', () => {
    const wrapper = mount(AppAlert, {
      props: { tone: 'danger' },
      slots: { default: 'Unable to save.' },
    });

    const alert = wrapper.get('[data-app-alert]');

    expect(alert.attributes('role')).toBe('alert');
    expect(alert.attributes('data-tone')).toBe('danger');
    expect(alert.classes()).toContain('dark:bg-red-950/45');
    expect(alert.classes()).toContain('dark:text-red-100');
  });
});
