import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterAll, afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  getSchoolSubscription: vi.fn(),
  listGenerationJobs: vi.fn(),
  enqueueGenerationJob: vi.fn(),
  cancelGenerationJob: vi.fn(),
  finalizeGenerationJob: vi.fn(),
  getScheduleEntries: vi.fn(),
  listScheduleVersions: vi.fn(),
  push: vi.fn(),
}));

vi.mock('@/shared/lib/env', () => ({
  isServerGenerationAvailable: true,
  isBackendSchedulesEnabled: true,
  isBackendSubscriptionsEnabled: true,
  isBackendGenerationJobsEnabled: true,
}));
vi.mock('vue-router', () => ({ useRouter: () => ({ push: mocks.push }) }));
vi.mock('@/features/subscriptions/services/subscriptionsService', () => ({
  getSchoolSubscription: mocks.getSchoolSubscription,
}));
vi.mock('../services/generationJobsApi', () => ({
  listGenerationJobs: mocks.listGenerationJobs,
  enqueueGenerationJob: mocks.enqueueGenerationJob,
  cancelGenerationJob: mocks.cancelGenerationJob,
  finalizeGenerationJob: mocks.finalizeGenerationJob,
}));
vi.mock('../services/scheduleApi', () => ({
  getScheduleEntries: mocks.getScheduleEntries,
  listScheduleVersions: mocks.listScheduleVersions,
}));

import GenerationJobsPanel from './GenerationJobsPanel.vue';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '20000000-0000-4000-8000-000000000001';
const versionUuid = '30000000-0000-4000-8000-000000000001';
const jobUuid = '40000000-0000-4000-8000-000000000001';

const stagedJob = {
  job_uuid: jobUuid,
  status: 'result_ready',
  solver_kind: 'ortools_cp_sat',
  seed: 2026,
  time_limit_ms: 300000,
  expected_meeting_count: 358,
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
};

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
  const wrapper = mount(GenerationJobsPanel, {
    attachTo: document.body,
    props: {
      schoolUuid,
      academicTermUuid: termUuid,
      canGenerate: true,
      ready: true,
    },
    global: {
      plugins: [[VueQueryPlugin, { queryClient }]],
      stubs: {
        RouterLink: true,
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
  mocks.listScheduleVersions.mockResolvedValue([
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
  ]);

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
  vi.useRealTimers();
});

describe('GenerationJobsPanel', () => {
  it('shows accessible red validation feedback for an incomplete scoped run', async () => {
    const wrapper = mountPanel();
    await flushPromises();

    const queueButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Advanced options'));
    if (!queueButton) throw new Error('Advanced options button was not found.');
    expect(queueButton.attributes('disabled')).toBeUndefined();
    await queueButton.trigger('click');
    await flushPromises();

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
    expect(wrapper.get('#advanced-scope-resource-error').text()).toBe('Select a teacher');
    expect(mocks.enqueueGenerationJob).not.toHaveBeenCalled();
  });

  it.each([
    ['queued', 'Queued', 'Since requested', '5s', '6s'],
    ['leased', 'Generating', 'Elapsed time', '2s', '3s'],
  ])(
    'shows details and an updating timer for a %s job',
    async (status, label, timer, before, after) => {
      vi.useFakeTimers({ toFake: ['Date', 'setInterval', 'clearInterval'] });
      vi.setSystemTime(new Date('2026-12-02T00:00:05.000Z'));
      mocks.listGenerationJobs.mockResolvedValue([
        {
          ...stagedJob,
          status,
          started_at: status === 'leased' ? '2026-12-02T00:00:03.000Z' : null,
          result_metrics: {},
        },
      ]);
      const wrapper = mountPanel();
      await flushPromises();

      const statusMessage = wrapper.get('[role="status"]');
      expect(statusMessage.text()).toBe(label);
      const indicator = statusMessage.get('svg[aria-hidden="true"]');
      expect(indicator.classes()).toContain('animate-spin');
      expect(indicator.classes()).toContain('motion-reduce:animate-none');

      const details = wrapper.get('[aria-label="Generation details"]');
      expect(details.text()).toContain(timer);
      expect(details.text()).toContain('358');
      expect(details.text()).toContain('5m');
      expect(details.text()).toContain('Full timetable');
      expect(details.get('time').text()).toBe(before);
      vi.advanceTimersByTime(1000);
      await flushPromises();
      expect(details.get('time').text()).toBe(after);
      expect(statusMessage.text()).toBe(label);
    },
  );

  it('saves a ready result and opens the selected timetable in one action', async () => {
    mocks.listGenerationJobs.mockResolvedValue([stagedJob]);
    mocks.finalizeGenerationJob.mockResolvedValue({ schedule_version_uuid: versionUuid });
    const wrapper = mountPanel();
    await flushPromises();

    expect(wrapper.get('[role="status"]').text()).toBe('Draft ready');
    expect(wrapper.find('[role="status"] svg').exists()).toBe(false);
    expect(wrapper.get('[aria-label="Generation details"]').text()).toContain('Solver runtime');
    expect(wrapper.find('[aria-label="Generation details"] time').exists()).toBe(false);
    const open = wrapper.findAll('button').find((button) => button.text() === 'Open draft');
    expect(open).toBeDefined();
    await open?.trigger('click');
    await flushPromises();

    expect(mocks.finalizeGenerationJob).toHaveBeenCalledWith(schoolUuid, jobUuid);
    expect(mocks.push).toHaveBeenCalledWith({ name: 'timetable', query: { version: versionUuid } });
  });

  it('keeps the latest timeout and retry details visible after a run ends', async () => {
    mocks.listGenerationJobs.mockResolvedValue([
      {
        ...stagedJob,
        status: 'timed_out',
        regeneration_scope: 'teacher',
        attempt_count: 2,
        expected_meeting_count: undefined,
      },
    ]);
    const wrapper = mountPanel();
    await flushPromises();

    expect(wrapper.get('[role="status"]').text()).toBe('Time limit reached');
    expect(wrapper.text()).toContain('before finding a complete timetable');
    const details = wrapper.get('[aria-label="Generation details"]');
    expect(details.text()).toContain('One teacher');
    const attempt = details.findAll('div').find((item) => item.get('dt').text() === 'Attempt');
    expect(attempt?.get('dd').text()).toBe('2');
    expect(details.text()).not.toContain('Required meetings');
  });

  it('queues a standard run with a 30-second budget without the advanced entitlement', async () => {
    mocks.getSchoolSubscription.mockResolvedValue({ is_writable: true, entitlements: {} });
    const wrapper = mountPanel();
    await flushPromises();
    const generate = wrapper.findAll('button').find((button) => button.text() === 'Generate draft');
    expect(generate).toBeDefined();
    await generate?.trigger('click');
    await flushPromises();
    expect(mocks.enqueueGenerationJob).toHaveBeenCalledWith(
      schoolUuid,
      termUuid,
      expect.objectContaining({ regeneration_scope: 'full', time_limit_ms: 30_000 }),
      expect.objectContaining({ advanced: false }),
    );
  });

  it('reuses the same request key after a failed submission', async () => {
    mocks.enqueueGenerationJob.mockRejectedValueOnce(new Error('Connection interrupted'));
    const wrapper = mountPanel();
    await flushPromises();
    const generate = wrapper.findAll('button').find((button) => button.text() === 'Generate draft');
    await generate?.trigger('click');
    await flushPromises();
    expect(wrapper.text()).toContain('Connection interrupted');
    await generate?.trigger('click');
    await flushPromises();
    const firstOptions: unknown = mocks.enqueueGenerationJob.mock.calls[0]?.[3];
    expect(mocks.enqueueGenerationJob.mock.calls[1]?.[3]).toEqual(firstOptions);
  });
});
