import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  getPlatformOverview: vi.fn(),
  listPlatformSchools: vi.fn(),
  listPlatformBillingRequests: vi.fn(),
  listPlatformCurriculumReviews: vi.fn(),
  listPlatformSubscriptionPlans: vi.fn(),
  listPlatformAuditLogs: vi.fn(),
  reviewPlatformCurriculumVersion: vi.fn(),
  saveSubscriptionPlan: vi.fn(),
}));

vi.mock('vue-router', () => ({
  RouterLink: { template: '<a><slot /></a>' },
  useRouter: () => ({ replace: vi.fn() }),
}));
vi.mock('@/features/auth/stores/auth', () => ({
  useAuthStore: () => ({ signOut: vi.fn() }),
}));
vi.mock('@/shared/composables/useToast', () => ({
  useToast: () => ({ success: vi.fn() }),
}));
vi.mock('../services/platformService', () => ({
  getPlatformOverview: mocks.getPlatformOverview,
  listPlatformSchools: mocks.listPlatformSchools,
  listPlatformBillingRequests: mocks.listPlatformBillingRequests,
  listPlatformCurriculumReviews: mocks.listPlatformCurriculumReviews,
  listPlatformSubscriptionPlans: mocks.listPlatformSubscriptionPlans,
  listPlatformAuditLogs: mocks.listPlatformAuditLogs,
  reviewPlatformCurriculumVersion: mocks.reviewPlatformCurriculumVersion,
  reviewBillingRequest: vi.fn(),
  saveSubscriptionPlan: mocks.saveSubscriptionPlan,
  updatePlatformSchoolStatus: vi.fn(),
}));

import PlatformAdminPage from './PlatformAdminPage.vue';

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(): VueWrapper {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(PlatformAdminPage, {
    attachTo: document.body,
    global: {
      plugins: [[VueQueryPlugin, { queryClient }]],
      stubs: {
        FormDrawer: {
          props: ['open', 'title', 'description', 'closeDisabled'],
          emits: ['close'],
          template:
            '<aside v-if="open" data-test="drawer"><h2>{{ title }}</h2><slot/><footer><slot name="footer"/></footer></aside>',
        },
      },
    },
  });
  mounted.push({ wrapper, queryClient });
  return wrapper;
}

beforeEach(() => {
  for (const mock of Object.values(mocks)) mock.mockReset();
  mocks.getPlatformOverview.mockResolvedValue({
    active_school_count: 1,
    suspended_school_count: 0,
    trialing_subscription_count: 1,
    active_subscription_count: 0,
    read_only_subscription_count: 0,
    pending_billing_request_count: 0,
  });
  mocks.listPlatformSchools.mockResolvedValue([]);
  mocks.listPlatformBillingRequests.mockResolvedValue([]);
  mocks.listPlatformSubscriptionPlans.mockResolvedValue([]);
  mocks.listPlatformAuditLogs.mockResolvedValue([]);
  mocks.listPlatformCurriculumReviews.mockResolvedValue([
    {
      school_uuid: '10000000-0000-4000-8000-000000000001',
      school_name: 'Bayani Demonstration High School',
      curriculum_uuid: '20000000-0000-4000-8000-000000000001',
      curriculum_name: 'MATATAG fixture',
      version_uuid: '30000000-0000-4000-8000-000000000001',
      version_label: '2026 review',
      effective_from: '2026-06-01',
      effective_to: null,
      verification_status: 'pending_review',
      policy_reference: 'https://www.deped.gov.ph/example.pdf',
      requirement_count: 8,
      review_decision: null,
      review_notes: null,
      reviewed_at: null,
      submitted_at: '2026-12-02T00:00:00.000Z',
    },
  ]);
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('PlatformAdminPage curriculum review', () => {
  it('keeps the review drawer open with accessible notes validation', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const curriculumTab = wrapper
      .findAll('[role="tab"]')
      .find((tab) => tab.text().includes('Curriculum reviews'));
    if (!curriculumTab) throw new Error('Curriculum review tab was not found.');
    await curriculumTab.trigger('click');

    await wrapper.get('button[aria-label="Actions for MATATAG fixture"]').trigger('click');
    const reviewMenuItem = document.querySelector<HTMLButtonElement>(
      '[role="menuitem"][aria-label="Review"]',
    );
    if (!reviewMenuItem) throw new Error('Curriculum review menu item was not found.');
    reviewMenuItem.click();
    await flushPromises();
    await wrapper.get('#curriculum-review-form').trigger('submit');
    await vi.waitFor(() =>
      expect(wrapper.find('#curriculum-review-notes-error').exists()).toBe(true),
    );

    const notes = wrapper.get('#curriculum-review-notes');
    expect(notes.attributes()).toMatchObject({
      'aria-invalid': 'true',
      'aria-describedby': 'curriculum-review-notes-error',
    });
    expect(wrapper.get('#curriculum-review-notes-error').text()).toBe(
      'Explain the source review in at least 10 characters.',
    );
    expect(wrapper.find('[data-test="drawer"]').exists()).toBe(true);
    expect(mocks.reviewPlatformCurriculumVersion).not.toHaveBeenCalled();
  });
});

describe('PlatformAdminPage school actions', () => {
  it('opens a labeled row action menu before changing school status', async () => {
    mocks.listPlatformSchools.mockResolvedValue([
      {
        school_uuid: '10000000-0000-4000-8000-000000000001',
        name: 'Testing School',
        school_code: 'TEST',
        status: 'active',
        plan_name: 'Foundation',
        subscription_status: 'active',
        access_ends_at: null,
        member_count: 4,
        teacher_count: 12,
        section_count: 6,
        total_count: 1,
      },
    ]);
    const wrapper = mountPage();
    await flushPromises();

    const schoolsTab = wrapper
      .findAll('[role="tab"]')
      .find((tab) => tab.text().includes('Schools'));
    if (!schoolsTab) throw new Error('Schools tab was not found.');
    await schoolsTab.trigger('click');
    await wrapper.get('button[aria-label="Actions for Testing School"]').trigger('click');
    await flushPromises();

    const suspendButton = Array.from(document.body.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === 'Suspend school',
    );
    expect(suspendButton?.querySelector('svg')).not.toBeNull();
    suspendButton?.click();
    await flushPromises();

    expect(wrapper.find('[data-test="drawer"]').exists()).toBe(true);
  });
});

describe('PlatformAdminPage subscription plans', () => {
  it('suggests an editable code from a new plan name', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const plansTab = wrapper.findAll('[role="tab"]').find((tab) => tab.text().includes('Plans'));
    if (!plansTab) throw new Error('Plans tab was not found.');
    await plansTab.trigger('click');

    const newPlanButton = wrapper.findAll('button').find((button) => button.text() === 'New plan');
    if (!newPlanButton) throw new Error('New plan button was not found.');
    await newPlanButton.trigger('click');

    await wrapper.get('#plan-name').setValue('Regional Enterprise Plan');
    await flushPromises();
    expect((wrapper.get('#plan-code').element as HTMLInputElement).value).toBe(
      'regional_enterprise_plan',
    );

    await wrapper.get('#plan-code').setValue('regional_custom');
    await wrapper.get('#plan-name').setValue('Renamed Plan');
    await flushPromises();
    expect((wrapper.get('#plan-code').element as HTMLInputElement).value).toBe('regional_custom');
  });
});
