import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  listPeriods: vi.fn(),
  savePeriod: vi.fn(),
  archivePeriod: vi.fn(),
  applyDepedCalendarSetup: vi.fn(),
  loadSchools: vi.fn(),
  requestConfirmation: vi.fn(),
  toastSuccess: vi.fn(),
}));

vi.mock('@/features/settings/stores/context', () => ({
  useContextStore: () => ({
    activeSchoolUuid: '10000000-0000-4000-8000-000000000001',
    activeSchoolYearUuid: '20000000-0000-4000-8000-000000000001',
    activeSchool: {
      role_codes: ['school_administrator'],
      school_year_name: 'SY 2026–2027',
    },
    loadSchools: mocks.loadSchools,
  }),
}));

vi.mock('@/shared/composables/useToast', () => ({
  useToast: () => ({ success: mocks.toastSuccess }),
}));

vi.mock('@/shared/composables/useConfirmationDialog', () => ({
  useConfirmationDialog: () => ({ requestConfirmation: mocks.requestConfirmation }),
}));

vi.mock('../services/periodsService', () => ({
  listPeriods: mocks.listPeriods,
  savePeriod: mocks.savePeriod,
  archivePeriod: mocks.archivePeriod,
  applyDepedCalendarSetup: mocks.applyDepedCalendarSetup,
  isAcademicTerm: (period: object) => 'sequence' in period,
}));

import AcademicPeriodsPage from './AcademicPeriodsPage.vue';

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(kind: 'school-years' | 'academic-terms' = 'school-years'): VueWrapper {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(AcademicPeriodsPage, {
    props: { kind },
    global: {
      plugins: [[VueQueryPlugin, { queryClient }]],
      stubs: {
        FormDrawer: {
          props: ['open', 'title', 'description', 'closeDisabled'],
          emits: ['close'],
          template: '<aside v-if="open" data-test="drawer"><slot /></aside>',
        },
      },
    },
  });
  mounted.push({ wrapper, queryClient });
  return wrapper;
}

async function openCreateDrawer(wrapper: VueWrapper): Promise<void> {
  const button = wrapper.findAll('button').find((item) => item.text().includes('Add school year'));
  if (!button) throw new Error('Add school year button was not found.');
  await button.trigger('click');
}

beforeEach(() => {
  for (const mock of Object.values(mocks)) mock.mockReset();
  mocks.listPeriods.mockResolvedValue([]);
  mocks.savePeriod.mockResolvedValue({});
  mocks.applyDepedCalendarSetup.mockResolvedValue({
    school_year_uuid: '20000000-0000-4000-8000-000000000001',
    school_year_starts_on: '2026-06-08',
    school_year_ends_on: '2027-04-08',
    academic_term_count: 3,
  });
  mocks.requestConfirmation.mockResolvedValue(true);
  mocks.loadSchools.mockResolvedValue(undefined);
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('AcademicPeriodsPage drawer submission', () => {
  it('closes the drawer after a successful save', async () => {
    const wrapper = mountPage();
    await flushPromises();

    await openCreateDrawer(wrapper);
    expect(wrapper.find('[data-test="drawer"]').exists()).toBe(true);
    expect(wrapper.get('[data-test="drawer"] button[type="submit"]').text()).toBe('Save');

    await wrapper.get('[data-test="drawer"] form').trigger('submit');
    await vi.waitFor(() => expect(mocks.savePeriod).toHaveBeenCalledOnce());
    await vi.waitFor(() => expect(wrapper.find('[data-test="drawer"]').exists()).toBe(false));
  });

  it('keeps the drawer open when persistence fails', async () => {
    mocks.savePeriod.mockRejectedValue(new Error('Save failed.'));
    const wrapper = mountPage();
    await flushPromises();

    await openCreateDrawer(wrapper);
    await wrapper.get('[data-test="drawer"] form').trigger('submit');
    await vi.waitFor(() => expect(mocks.savePeriod).toHaveBeenCalledOnce());

    expect(wrapper.find('[data-test="drawer"]').exists()).toBe(true);
    expect(wrapper.get('[role="alert"]').text()).toContain('Save failed.');
  });

  it('labels an existing-record submission as Update', async () => {
    mocks.listPeriods.mockResolvedValue([
      {
        uuid: '30000000-0000-4000-8000-000000000001',
        name: 'SY 2026–2027',
        starts_on: '2026-06-01',
        ends_on: '2027-03-31',
        is_active: true,
      },
    ]);
    const wrapper = mountPage();
    await flushPromises();

    await wrapper.get('button[aria-label="Actions for SY 2026–2027"]').trigger('click');
    const editMenuItem = document.querySelector<HTMLButtonElement>(
      '[role="menuitem"][aria-label="Edit"]',
    );
    if (!editMenuItem) throw new Error('Edit menu item was not found.');
    editMenuItem.click();
    await flushPromises();

    expect(wrapper.get('[data-test="drawer"] button[type="submit"]').text()).toBe('Update');
  });
});

describe('AcademicPeriodsPage reviewed calendar setup', () => {
  it('applies the confirmed three-term calendar through the authorized RPC', async () => {
    const wrapper = mountPage('academic-terms');
    await flushPromises();

    await wrapper.get('[data-test="apply-deped-calendar"]').trigger('click');

    await vi.waitFor(() => expect(mocks.requestConfirmation).toHaveBeenCalledOnce());
    await vi.waitFor(() =>
      expect(mocks.applyDepedCalendarSetup).toHaveBeenCalledWith(
        '10000000-0000-4000-8000-000000000001',
        '20000000-0000-4000-8000-000000000001',
        '2026-09-25',
        '2027-01-08',
      ),
    );
    await vi.waitFor(() =>
      expect(mocks.toastSuccess).toHaveBeenCalledWith('DepEd school calendar applied.'),
    );
    expect(mocks.loadSchools).toHaveBeenCalledWith('10000000-0000-4000-8000-000000000001');
  });

  it('shows a stable error when the calendar transaction is rejected', async () => {
    mocks.applyDepedCalendarSetup.mockRejectedValue(
      new Error(
        'An active review, approved, published, or historical schedule prevents automatic calendar changes',
      ),
    );
    const wrapper = mountPage('academic-terms');
    await flushPromises();

    await wrapper.get('[data-test="apply-deped-calendar"]').trigger('click');

    await vi.waitFor(() =>
      expect(wrapper.text()).toContain(
        'An active review, approved, published, or historical schedule prevents automatic calendar changes',
      ),
    );
  });
});
