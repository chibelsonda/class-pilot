import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import ScheduleDensityToggle from './ScheduleDensityToggle.vue';

describe('ScheduleDensityToggle', () => {
  it('exposes compact and comfortable density choices', async () => {
    const wrapper = mount(ScheduleDensityToggle, { props: { modelValue: 'compact' } });

    expect(
      wrapper
        .get('button[aria-label="Compact view, uniform card size"]')
        .attributes('aria-pressed'),
    ).toBe('true');

    await wrapper
      .get('button[aria-label="Comfortable view, one schedule per line"]')
      .trigger('click');

    expect(wrapper.emitted('update:modelValue')?.[0]).toEqual(['comfortable']);
    expect(wrapper.get('[role="group"]').attributes('aria-label')).toBe('Schedule density');
  });
});
