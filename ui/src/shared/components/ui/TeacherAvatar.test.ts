import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import TeacherAvatar from './TeacherAvatar.vue';

describe('TeacherAvatar', () => {
  it('uses the default teacher image when no photo is available', () => {
    const wrapper = mount(TeacherAvatar, { props: { name: 'Alex Santos', size: 'xs' } });

    expect(wrapper.get('img').attributes('src')).toBe('/default-teacher-avatar.svg');
    expect(wrapper.get('img').attributes('alt')).toBe('');
    expect(wrapper.get('img').classes()).toContain('size-6');
  });

  it('uses the signed teacher photo when one is available', () => {
    const wrapper = mount(TeacherAvatar, {
      props: { name: 'Alex Santos', src: 'https://example.test/signed-photo' },
    });

    expect(wrapper.get('img').attributes('src')).toBe('https://example.test/signed-photo');
  });

  it('falls back when the signed image cannot be loaded', async () => {
    const wrapper = mount(TeacherAvatar, {
      props: { name: 'Alex Santos', src: 'https://example.test/expired-photo' },
    });

    await wrapper.get('img').trigger('error');

    expect(wrapper.get('img').attributes('src')).toBe('/default-teacher-avatar.svg');
  });
});
