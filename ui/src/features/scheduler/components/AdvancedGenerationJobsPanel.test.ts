import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterAll, afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  getSchoolSubscription: vi.fn(),
  listGenerationJobs: vi.fn(),
  enqueueGenerationJob: vi.fn(),
  cancelGenerationJob: vi.fn(),
  finalizeGenerationJob: vi.fn(),
  getGenerationJobPreview: vi.fn(),
  getScheduleEntries: vi.fn(),
}));

vi.mock('@/shared/lib/env', () => ({ isAdvancedSolverAvailable: true }));
vi.mock('@/features/subscriptions/services/subscriptionsService', () => ({
  getSchoolSubscription: mocks.getSchoolSubscription,
}));
vi.mock('../services/generationJobsService', () => ({
  listGenerationJobs: mocks.listGenerationJobs,
  enqueueGenerationJob: mocks.enqueueGenerationJob,
  cancelGenerationJob: mocks.cancelGenerationJob,
  finalizeGenerationJob: mocks.finalizeGenerationJob,
  getGenerationJobPreview: mocks.getGenerationJobPreview,
}));
vi.mock('../services/scheduleService', () => ({ getScheduleEntries: mocks.getScheduleEntries }));

import AdvancedGenerationJobsPanel from './AdvancedGenerationJobsPanel.vue';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '20000000-0000-4000-8000-000000000001';
const versionUuid = '30000000-0000-4000-8000-000000000001';
const jobUuid = '40000000-0000-4000-8000-000000000001';

class ResizeObserverStub {
  observe(): void {}
  unobserve(): void {}
  disconnect(): void {}
}

beforeAll(() => vi.stubGlobal('ResizeObserver', ResizeObserverStub));
afterAll(() => vi.unstubAllGlobals());

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPanel(): VueWrapper {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(AdvancedGenerationJobsPanel, {
    attachTo: document.body,
    props: {
      schoolUuid,
      academicTermUuid: termUuid,
      canGenerate: true,
      readinessBlocked: false,
      versions: [
        {
          version_uuid: versionUuid,
          version_number: 2,
          status: 'draft',
          revision: 1,
          seed: 2026,
          entry_count: 1,
          created_at: '2026-12-01T00:00:00.000Z',
          published_at: null,
        },
      ],
      versionsLoading: false,
    },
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
  mocks.getSchoolSubscription.mockResolvedValue({
    is_writable: true,
    entitlements: { advanced_solver: { enabled: true, limit: null } },
  });
  mocks.listGenerationJobs.mockResolvedValue([]);
  mocks.getScheduleEntries.mockResolvedValue([
    {
      teacher_uuid: '50000000-0000-4000-8000-000000000001',
      teacher_name: 'Alex Santos',
      target_uuid: '60000000-0000-4000-8000-000000000001',
      target_name: '7 Rizal',
    },
  ]);
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('AdvancedGenerationJobsPanel', () => {
  it('shows accessible red validation feedback for an incomplete scoped run', async () => {
    const wrapper = mountPanel();
    await flushPromises();

    const queueButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Queue advanced run'));
    if (!queueButton) throw new Error('Queue advanced run button was not found.');
    expect(queueButton.attributes('disabled')).toBeUndefined();
    await queueButton.trigger('click');

    await wrapper.get('#advanced-base-version').setValue(versionUuid);
    await wrapper.get('#advanced-generation-scope').setValue('teacher');
    await wrapper.get('#advanced-generation-form').trigger('submit');
    await flushPromises();
    await vi.waitFor(() =>
      expect(wrapper.find('#advanced-scope-resource-error').exists()).toBe(true),
    );

    const resourceSelect = wrapper.get('#advanced-scope-resource');
    expect(resourceSelect.attributes()).toMatchObject({
      'aria-invalid': 'true',
      'aria-describedby': 'advanced-scope-resource-error',
    });
    expect(resourceSelect.classes()).toContain('border-red-500');
    expect(wrapper.get('#advanced-scope-resource-error').text()).toBe('Select a teacher');
    expect(mocks.enqueueGenerationJob).not.toHaveBeenCalled();
  });

  it('requires explicit confirmation after rendering the staged placement preview', async () => {
    mocks.listGenerationJobs.mockResolvedValue([
      {
        job_uuid: jobUuid,
        status: 'result_ready',
        solver_kind: 'ortools_cp_sat',
        seed: 2026,
        time_limit_ms: 300000,
        regeneration_scope: 'full',
        baseline_schedule_version_uuid: null,
        scope_resource_uuid: null,
        attempt_count: 1,
        failure_code: null,
        schedule_version_uuid: null,
        result_metrics: { elapsed_ms: 1250, explored_nodes: 42, objective_value: 8 },
        cancel_requested_at: null,
        started_at: '2026-12-02T00:00:00.000Z',
        completed_at: null,
        requested_at: '2026-12-02T00:00:00.000Z',
      },
    ]);
    mocks.getGenerationJobPreview.mockResolvedValue([
      {
        job_uuid: jobUuid,
        assignment_uuid: '70000000-0000-4000-8000-000000000001',
        meeting_index: 0,
        teacher_uuid: '50000000-0000-4000-8000-000000000001',
        teacher_name: 'Alex Santos',
        subject_uuid: '80000000-0000-4000-8000-000000000001',
        subject_code: 'MATH7',
        subject_name: 'Mathematics 7',
        target_type: 'section',
        target_uuid: '60000000-0000-4000-8000-000000000001',
        target_name: '7 Rizal',
        room_uuid: '90000000-0000-4000-8000-000000000001',
        room_name: 'Room 201',
        time_slot_uuid: 'a0000000-0000-4000-8000-000000000001',
        day_of_week: 1,
        starts_at_minute: 450,
        ends_at_minute: 510,
        is_locked: false,
        total_count: 1,
      },
    ]);
    const wrapper = mountPanel();
    await flushPromises();

    await wrapper.get('button[aria-label="Actions for Result ready job"]').trigger('click');
    await flushPromises();
    const reviewButton = Array.from(document.body.querySelectorAll('button')).find(
      (button) => button.textContent?.trim() === 'Review result',
    );
    if (!reviewButton) throw new Error('Review result button was not found.');
    reviewButton.click();
    await flushPromises();

    expect(wrapper.text()).toContain('MATH7 · 7 Rizal');
    expect(wrapper.text()).toContain('Alex Santos · Room 201');
    await wrapper.get('#finalize-generation-job-form').trigger('submit');
    await flushPromises();
    await vi.waitFor(() =>
      expect(wrapper.find('#finalize-generation-confirm-error').exists()).toBe(true),
    );

    const confirmation = wrapper.get('input[type="checkbox"]');
    expect(confirmation.attributes()).toMatchObject({
      'aria-invalid': 'true',
      'aria-describedby': 'finalize-generation-confirm-error',
    });
    expect(confirmation.classes()).toContain('border-red-500');
    expect(wrapper.get('#finalize-generation-confirm-error').text()).toBe(
      'Confirm that you reviewed the solver result',
    );
    expect(mocks.finalizeGenerationJob).not.toHaveBeenCalled();
  });
});
