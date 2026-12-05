import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  getSchoolProfile: vi.fn(),
  loadSchools: vi.fn(),
  removeSchoolLogo: vi.fn(),
  saveSchoolProfile: vi.fn(),
  uploadSchoolLogo: vi.fn(),
}));

vi.mock('@/shared/lib/env', () => ({
  isBackendSchoolProfileEnabled: true,
}));
vi.mock('@/features/settings/stores/context', () => ({
  useContextStore: () => ({
    activeSchoolUuid: '10000000-0000-4000-8000-000000000001',
    loadSchools: mocks.loadSchools,
  }),
}));
vi.mock('@/shared/composables/useToast', () => ({
  useToast: () => ({ success: vi.fn() }),
}));
vi.mock('../services/schoolProfileService', () => ({
  getSchoolProfile: mocks.getSchoolProfile,
  removeSchoolLogo: mocks.removeSchoolLogo,
  saveSchoolProfile: mocks.saveSchoolProfile,
  schoolLogoUrl: (path: string | null) => (path ? `https://example.test/${path}` : null),
  uploadSchoolLogo: mocks.uploadSchoolLogo,
}));

import SettingsPage from './SettingsPage.vue';
import { LIVE_UPDATES_STORAGE_KEY } from '../composables/useLiveUpdatesPreference';

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(): VueWrapper {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(SettingsPage, {
    attachTo: document.body,
    global: {
      plugins: [[VueQueryPlugin, { queryClient }]],
      stubs: {
        FormDrawer: {
          props: ['open'],
          emits: ['close'],
          template: '<aside v-if="open"><slot /></aside>',
        },
      },
    },
  });
  mounted.push({ wrapper, queryClient });
  return wrapper;
}

beforeEach(() => {
  localStorage.clear();
  for (const mock of Object.values(mocks)) mock.mockReset();
  mocks.getSchoolProfile.mockResolvedValue({
    school_uuid: '10000000-0000-4000-8000-000000000001',
    name: 'Testing School',
    school_code: 'TEST',
    school_type: 'public_secondary',
    region: 'Region IV-A',
    schools_division: 'Testing Division',
    district: 'Testing District',
    address: 'Testing address',
    school_head_name: 'Test Principal',
    contact_email: 'principal@example.test',
    contact_phone: '',
    logo_asset_uuid: null,
    supported_grade_levels: [7, 8, 9, 10, 11, 12],
    timezone: 'Asia/Manila',
    status: 'active',
    can_manage: true,
  });
  Object.defineProperty(URL, 'createObjectURL', {
    configurable: true,
    value: vi.fn(() => 'blob:school-logo'),
  });
  Object.defineProperty(URL, 'revokeObjectURL', {
    configurable: true,
    value: vi.fn(),
  });
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('SettingsPage local backend', () => {
  it('renders the local logo upload control', async () => {
    const wrapper = mountPage();
    await flushPromises();
    await wrapper.get('button').trigger('click');
    expect(wrapper.find('#school-logo-input').exists()).toBe(true);
    expect(wrapper.text()).toContain('Testing School');
  });

  it('supports clicking, keyboard selection, and dropping a school logo', async () => {
    const wrapper = mountPage();
    await flushPromises();
    await wrapper.get('button').trigger('click');

    const logoDropzone = wrapper.get(
      '[role="button"][aria-label="Choose or drop a school logo"]',
    );
    expect(logoDropzone.text()).toContain('Click to choose or drag and drop');

    const inputClick = vi.spyOn(HTMLInputElement.prototype, 'click');
    await logoDropzone.trigger('keydown', { key: 'Enter' });
    expect(inputClick).toHaveBeenCalled();
    inputClick.mockRestore();

    const file = new File(['synthetic school logo'], 'school-logo.png', { type: 'image/png' });
    await logoDropzone.trigger('drop', { dataTransfer: { files: [file] } });

    expect(logoDropzone.get('img').attributes('alt')).toBe('School logo preview');
    expect(logoDropzone.get('img').attributes('src')).toMatch(/^blob:/);
    expect(logoDropzone.text()).toContain('Selected: school-logo.png');

    wrapper.unmount();
  });
});

describe('SettingsPage live collaboration preference', () => {
  it('lets the user disable live updates and persists the choice', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const liveUpdatesSwitch = wrapper.get('[role="switch"]');
    expect(liveUpdatesSwitch.attributes('aria-checked')).toBe('true');

    await liveUpdatesSwitch.trigger('click');

    expect(liveUpdatesSwitch.attributes('aria-checked')).toBe('false');
    expect(wrapper.text()).toContain('Disabled');
    expect(localStorage.getItem(LIVE_UPDATES_STORAGE_KEY)).toBe('false');
  });
});
