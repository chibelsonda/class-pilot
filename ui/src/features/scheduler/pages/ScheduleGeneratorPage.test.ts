import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { createPinia, setActivePinia } from 'pinia';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  cancel: vi.fn(),
  getReadiness: vi.fn(),
  solve: vi.fn(),
}));

vi.mock('@/shared/lib/env', () => ({
  isBackendReadinessEnabled: true,
}));
vi.mock('@/features/scheduling-inputs/services/schedulingInputsService', () => ({
  getReadiness: mocks.getReadiness,
}));
vi.mock('../composables/useScheduleWorker', () => ({
  useScheduleWorker: () => ({ solve: mocks.solve, cancel: mocks.cancel }),
}));

import { useContextStore } from '@/features/settings/stores/context';
import ScheduleGeneratorPage from './ScheduleGeneratorPage.vue';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const schoolYearUuid = '20000000-0000-4000-8000-000000000001';
const termUuid = '30000000-0000-4000-8000-000000000001';
const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(): VueWrapper {
  const pinia = createPinia();
  setActivePinia(pinia);
  const context = useContextStore();
  context.$patch({
    activeSchoolUuid: schoolUuid,
    activeSchoolYearUuid: schoolYearUuid,
    activeTermUuid: termUuid,
    schools: [
      {
        school_uuid: schoolUuid,
        membership_uuid: '40000000-0000-4000-8000-000000000001',
        name: 'Testing School',
        school_code: 'TEST',
        timezone: 'Asia/Manila',
        role_codes: ['school_scheduler'],
        school_year_uuid: schoolYearUuid,
        school_year_name: 'SY 2026–2027',
        academic_term_uuid: termUuid,
        academic_term_name: 'First Semester',
      },
    ],
  });
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });
  const wrapper = mount(ScheduleGeneratorPage, {
    global: {
      plugins: [pinia, [VueQueryPlugin, { queryClient }]],
      stubs: {
        GenerationJobsPanel: true,
        FormDrawer: true,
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

describe('ScheduleGeneratorPage', () => {
  beforeEach(() => {
    mocks.getReadiness.mockReset().mockResolvedValue([]);
  });

  afterEach(() => {
    while (mounted.length) {
      const item = mounted.pop();
      item?.wrapper.unmount();
      item?.queryClient.clear();
    }
  });

  it('keeps generation disabled when readiness cannot be checked', async () => {
    mocks.getReadiness.mockRejectedValue(new Error('Readiness unavailable'));
    const wrapper = mountPage();
    await flushPromises();

    expect(wrapper.get('generation-jobs-panel-stub').attributes('ready')).toBe('false');
    expect(wrapper.text()).toContain('Readiness unavailable');
    expect(mocks.solve).not.toHaveBeenCalled();
  });

  it('links actionable readiness alerts to the page that can resolve them', async () => {
    mocks.getReadiness.mockResolvedValue([
      {
        code: 'no_shifts',
        severity: 'error',
        entity_type: 'academic_term',
        entity_uuid: termUuid,
        message: 'Add at least one active schedule shift.',
      },
      {
        code: 'teacher_without_availability',
        severity: 'error',
        entity_type: 'teacher',
        entity_uuid: '50000000-0000-4000-8000-000000000001',
        message: 'Add an available window for Alex Santos.',
      },
      {
        code: 'missing_room_type',
        severity: 'error',
        entity_type: 'teaching_assignment',
        entity_uuid: '60000000-0000-4000-8000-000000000001',
        message: 'No active room satisfies the required room type Laboratory.',
      },
      {
        code: 'future_diagnostic',
        severity: 'warning',
        entity_type: 'academic_term',
        entity_uuid: termUuid,
        message: 'Review a future scheduling condition.',
      },
    ]);

    const wrapper = mountPage();
    await flushPromises();

    const actions = wrapper.findAll('[data-test="readiness-action"]');
    expect(actions.map((action) => action.attributes('data-route'))).toEqual([
      'shifts',
      'teacher-availability',
      'rooms',
    ]);
    expect(actions[0]?.attributes('aria-label')).toContain(
      'Add at least one active schedule shift.',
    );
    expect(actions[0]?.text()).toContain('Fix in Shifts');
    expect(wrapper.get('[data-readiness-code="future_diagnostic"]').element.tagName).toBe('LI');
  });
});
