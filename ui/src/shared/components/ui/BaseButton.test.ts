import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import BaseButton from './BaseButton.vue';

describe('BaseButton', () => {
  it('uses the requested native type and disabled state', () => {
    const wrapper = mount(BaseButton, {
      props: { type: 'submit', disabled: true },
      slots: { default: 'Save' },
    });
    const button = wrapper.get('button');
    expect(button.attributes('type')).toBe('submit');
    expect(button.attributes()).toHaveProperty('disabled');
    expect(button.text()).toBe('Save');
  });
});
