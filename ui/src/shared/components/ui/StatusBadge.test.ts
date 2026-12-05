import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import StatusBadge from './StatusBadge.vue';

describe('StatusBadge', () => {
  it('uses slightly rounded corners instead of a pill shape', () => {
    const wrapper = mount(StatusBadge, {
      props: { tone: 'success' },
      slots: { default: 'Ready' },
    });

    expect(wrapper.attributes('data-ui')).toBe('status-badge');
    expect(wrapper.classes()).toContain('rounded-md');
    expect(wrapper.classes()).not.toContain('rounded-full');
  });
});
