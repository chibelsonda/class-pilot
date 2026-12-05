import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import SchoolBrandMark from './SchoolBrandMark.vue';

describe('SchoolBrandMark', () => {
  it('renders the configured school logo as a decorative image with accessible context', () => {
    const wrapper = mount(SchoolBrandMark, {
      props: { logoUrl: 'https://example.test/school-logo.png', schoolName: 'Bonifacio High' },
    });

    const logo = wrapper.get('[data-test="school-sidebar-logo"]');
    expect(logo.attributes('src')).toBe('https://example.test/school-logo.png');
    expect(logo.attributes('alt')).toBe('');
    expect(wrapper.text()).toContain('Bonifacio High branding');
  });

  it('falls back to the ClassPilot mark when no logo is configured or the image fails', async () => {
    const wrapper = mount(SchoolBrandMark, {
      props: { logoUrl: null, schoolName: 'Bonifacio High' },
    });

    expect(wrapper.find('[data-test="school-sidebar-logo"]').exists()).toBe(false);
    expect(wrapper.get('[data-test="school-sidebar-logo-fallback"]')).toBeTruthy();

    await wrapper.setProps({ logoUrl: 'https://example.test/broken.png' });
    await wrapper.get('[data-test="school-sidebar-logo"]').trigger('error');

    expect(wrapper.find('[data-test="school-sidebar-logo"]').exists()).toBe(false);
    expect(wrapper.get('[data-test="school-sidebar-logo-fallback"]')).toBeTruthy();
  });
});
