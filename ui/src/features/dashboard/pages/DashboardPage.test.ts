import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  getDashboardSummary: vi.fn(),
  getReadiness: vi.fn(),
}));

vi.mock('@/shared/lib/env', () => ({
  isBackendDashboardEnabled: true,
  isBackendReadinessEnabled: true,
}));
vi.mock('@/features/auth/stores/auth', () => ({
  useAuthStore: () => ({ displayName: 'Maria Santos' }),
}));
vi.mock('@/features/settings/stores/context', () => ({
  useContextStore: () => ({
    activeSchoolUuid: '10000000-0000-4000-8000-000000000001',
    activeTermUuid: '20000000-0000-4000-8000-000000000001',
    activeSchool: {
      name: 'Rizal National High School',
      academic_term_name: 'First Semester',
      role_codes: ['school_scheduler'],
    },
  }),
}));
vi.mock('@/features/scheduling-inputs/services/schedulingInputsService', () => ({
  getReadiness: mocks.getReadiness,
}));
vi.mock('../services/dashboardService', () => ({
  getDashboardSummary: mocks.getDashboardSummary,
}));

import DashboardPage from './DashboardPage.vue';

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(): VueWrapper {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(DashboardPage, {
    global: {
      plugins: [[VueQueryPlugin, { queryClient }]],
      stubs: {
        RouterLink: {
          props: ['to'],
          template: '<a :data-route="to.name"><slot /></a>',
        },
      },
    },
  });
  mounted.push({ wrapper, queryClient });
  return wrapper;
}

beforeEach(() => {
  mocks.getDashboardSummary.mockReset().mockResolvedValue({
    school_uuid: '10000000-0000-4000-8000-000000000001',
    teacher_count: 24,
    department_count: 6,
    subject_count: 12,
    section_count: 18,
    room_count: 20,
    assignment_count: 48,
    schedule_version_count: 0,
    published_schedule_count: 0,
  });
  mocks.getReadiness.mockReset().mockResolvedValue([]);
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('DashboardPage', () => {
  it('shows school-focused guidance without developer terminology or test controls', async () => {
    const wrapper = mountPage();
    await flushPromises();

    expect(wrapper.text()).toContain('Welcome back, Maria Santos.');
    expect(wrapper.text()).toContain('Rizal National High School');
    expect(wrapper.text()).toContain('6 of 6 complete');
    expect(wrapper.text()).toContain('Create your first timetable.');
    expect(wrapper.find('[data-route="scheduler"]').exists()).toBe(true);

    for (const technicalText of [
      'Implementation readiness',
      'database boundary',
      'RLS',
      'solver',
      'synthetic fixture',
      'Backend connection',
    ]) {
      expect(wrapper.text()).not.toContain(technicalText);
    }
  });

  it('guides an incomplete school to the first missing setup step', async () => {
    mocks.getDashboardSummary.mockResolvedValue({
      school_uuid: '10000000-0000-4000-8000-000000000001',
      teacher_count: 0,
      department_count: 0,
      subject_count: 0,
      section_count: 0,
      room_count: 0,
      assignment_count: 0,
      schedule_version_count: 0,
      published_schedule_count: 0,
    });

    const wrapper = mountPage();
    await flushPromises();

    expect(wrapper.text()).toContain('1 of 6 complete');
    expect(wrapper.text()).toContain('Complete teachers.');
    expect(wrapper.find('[data-route="teachers"]').exists()).toBe(true);
  });

  it('prioritizes blocking schedule issues after setup is complete', async () => {
    mocks.getReadiness.mockResolvedValue([
      {
        code: 'teacher_without_availability',
        severity: 'error',
        entity_type: 'teacher',
        entity_uuid: '30000000-0000-4000-8000-000000000001',
        message: 'Add availability for Maria Santos.',
      },
    ]);

    const wrapper = mountPage();
    await flushPromises();

    expect(wrapper.text()).toContain('Resolve 1 schedule issue.');
    expect(wrapper.text()).toContain('1 to fix');
    expect(wrapper.find('[data-route="scheduling-readiness"]').exists()).toBe(true);
  });

  it('does not report that schedule checks are clear when they cannot be loaded', async () => {
    mocks.getReadiness.mockRejectedValue(new Error('Request failed'));

    const wrapper = mountPage();
    await flushPromises();

    expect(wrapper.text()).toContain('Schedule check unavailable');
    expect(wrapper.text()).toContain('Unavailable');
    expect(wrapper.text()).not.toContain('All clear');
    expect(wrapper.find('[data-route="scheduling-readiness"]').exists()).toBe(true);
  });
});
