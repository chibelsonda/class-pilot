import { mount } from '@vue/test-utils';
import { Form } from 'vee-validate';
import { describe, expect, it } from 'vitest';
import PasswordField from './PasswordField.vue';

describe('PasswordField', () => {
  it('reveals and conceals the password without clearing its value', async () => {
    const wrapper = mount({
      components: { Form, PasswordField },
      template: `
        <Form :initial-values="{ password: '' }">
          <PasswordField id="account-password" name="password" label="password" />
        </Form>
      `,
    });
    const input = wrapper.get('input');
    const toggle = wrapper.get('button');

    await input.setValue('secure password');
    expect(input.attributes('type')).toBe('password');
    expect(toggle.attributes()).toMatchObject({
      'aria-label': 'Show password',
      'aria-pressed': 'false',
      'aria-controls': 'account-password',
      type: 'button',
    });
    expect(input.attributes('id')).toBe('account-password');

    await toggle.trigger('click');

    expect(input.attributes('type')).toBe('text');
    expect(input.element).toHaveValue('secure password');
    expect(toggle.attributes()).toMatchObject({
      'aria-label': 'Hide password',
      'aria-pressed': 'true',
    });

    await toggle.trigger('click');

    expect(input.attributes('type')).toBe('password');
    expect(input.element).toHaveValue('secure password');
  });
});
