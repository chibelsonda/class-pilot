import { flushPromises, mount } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const mocks = vi.hoisted(() => ({
  getNotificationCenter: vi.fn(),
  getNotificationPreferences: vi.fn(),
  markNotificationsRead: vi.fn(),
  saveNotificationPreferences: vi.fn(),
  routerPush: vi.fn(),
}));

vi.mock('vue-router', () => ({ useRouter: () => ({ push: mocks.routerPush }) }));
vi.mock('@/features/settings/stores/context', () => ({
  useContextStore: () => ({
    activeSchoolUuid: '10000000-0000-4000-8000-000000000001',
  }),
}));
vi.mock('../services/notificationsService', () => ({
  getNotificationCenter: mocks.getNotificationCenter,
  getNotificationPreferences: mocks.getNotificationPreferences,
  markNotificationsRead: mocks.markNotificationsRead,
  saveNotificationPreferences: mocks.saveNotificationPreferences,
}));

import NotificationCenter from './NotificationCenter.vue';

const mounted: Array<{ queryClient: QueryClient; unmount: () => void }> = [];

function mountCenter() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(NotificationCenter, {
    attachTo: document.body,
    global: {
      plugins: [[VueQueryPlugin, { queryClient }]],
      stubs: {
        FormDrawer: {
          props: ['open', 'title', 'description', 'closeDisabled'],
          emits: ['close'],
          template:
            '<aside v-if="open" data-test="drawer"><h2>{{ title }}</h2><p>{{ description }}</p><slot/><footer><slot name="footer"/></footer></aside>',
        },
      },
    },
  });
  mounted.push({ queryClient, unmount: () => wrapper.unmount() });
  return wrapper;
}

beforeEach(() => {
  for (const mock of Object.values(mocks)) mock.mockReset();
  mocks.getNotificationCenter.mockResolvedValue({ unread_count: 0, notifications: [] });
  mocks.getNotificationPreferences.mockResolvedValue({
    schedule_submitted: true,
    schedule_approved: true,
    schedule_changes_requested: true,
    schedule_published: true,
    email_enabled: false,
  });
  mocks.saveNotificationPreferences.mockImplementation((_schoolUuid: string, values: unknown) =>
    Promise.resolve(values),
  );
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.unmount();
    item.queryClient.clear();
  }
});

describe('NotificationCenter', () => {
  it('lets the user explicitly opt in to email from the preferences drawer', async () => {
    const wrapper = mountCenter();
    await flushPromises();

    await wrapper.get('button[aria-label="Open notifications"]').trigger('click');
    await flushPromises();
    const settingsButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Notification preferences'));
    if (!settingsButton) throw new Error('Notification preferences action was not found.');
    await settingsButton.trigger('click');
    await flushPromises();

    const emailInput = wrapper.get<HTMLInputElement>('#preference-email');
    expect(emailInput.attributes('aria-invalid')).toBe('false');
    expect(wrapper.text()).toContain('Also send enabled in-app notifications');

    await emailInput.setValue(true);
    await wrapper.get('#notification-preferences-form').trigger('submit');
    await flushPromises();

    await vi.waitFor(() =>
      expect(mocks.saveNotificationPreferences).toHaveBeenCalledWith(
        schoolUuid,
        expect.objectContaining({ email_enabled: true }),
      ),
    );
  });
});
