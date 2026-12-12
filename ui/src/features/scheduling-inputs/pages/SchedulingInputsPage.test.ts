import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
  listAssignments: vi.fn(),
  listAvailability: vi.fn(),
  listRooms: vi.fn(),
  listSections: vi.fn(),
  listSubjects: vi.fn(),
  listConfigurations: vi.fn(),
  listTeachers: vi.fn(),
  getTeacherLoadPolicy: vi.fn(),
  getReadiness: vi.fn(),
  saveTeacherLoad: vi.fn(),
  saveAssignment: vi.fn(),
}));

vi.mock('@/features/settings/stores/context', () => ({
  useContextStore: () => ({
    activeSchoolUuid: '10000000-0000-4000-8000-000000000001',
    activeSchoolYearUuid: '20000000-0000-4000-8000-000000000001',
    activeTermUuid: '30000000-0000-4000-8000-000000000001',
    activeSchool: { role_codes: ['school_administrator'] },
  }),
}));

vi.mock('@/features/teachers/services/teachersService', () => ({
  listTeachers: mocks.listTeachers,
}));
vi.mock('@/features/rooms/services/roomsApi', () => ({
  listRooms: mocks.listRooms,
}));
vi.mock('@/features/sections/services/sectionsApi', () => ({
  listSections: mocks.listSections,
}));
vi.mock('@/features/subjects/services/subjectsApi', () => ({
  listSubjects: mocks.listSubjects,
}));
vi.mock('@/features/academic-config/services/configurationService', () => ({
  listConfigurations: mocks.listConfigurations,
  isLearningGroup: () => false,
}));
vi.mock('@/shared/composables/useToast', () => ({
  useToast: () => ({ success: vi.fn() }),
}));
vi.mock('@/shared/composables/useConfirmationDialog', () => ({
  useConfirmationDialog: () => ({ requestConfirmation: vi.fn() }),
}));
vi.mock('../services/schedulingInputsService', () => ({
  listAssignments: mocks.listAssignments,
  getTeacherLoadPolicy: mocks.getTeacherLoadPolicy,
  getReadiness: mocks.getReadiness,
  saveTeacherLoad: mocks.saveTeacherLoad,
  archiveAssignment: vi.fn(),
  archiveAvailability: vi.fn(),
  archiveShift: vi.fn(),
  archiveTimeSlot: vi.fn(),
  listAvailability: mocks.listAvailability,
  listShifts: vi.fn(),
  listTimeSlots: vi.fn(),
  saveAssignment: mocks.saveAssignment,
  saveAvailability: vi.fn(),
  saveShift: vi.fn(),
  saveTimeSlot: vi.fn(),
}));

import SchedulingInputsPage from './SchedulingInputsPage.vue';

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(kind: 'assignments' | 'availability' = 'assignments'): VueWrapper {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(SchedulingInputsPage, {
    attachTo: document.body,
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

beforeEach(() => {
  for (const mock of Object.values(mocks)) mock.mockReset();
  mocks.listAssignments.mockResolvedValue([]);
  mocks.listAvailability.mockResolvedValue([]);
  mocks.listRooms.mockResolvedValue({ items: [], total: 0 });
  mocks.listSections.mockResolvedValue({ items: [], total: 0 });
  mocks.listSubjects.mockResolvedValue({ items: [], total: 0 });
  mocks.listConfigurations.mockResolvedValue([]);
  mocks.listTeachers.mockResolvedValue({
    teachers: [
      {
        uuid: '40000000-0000-4000-8000-000000000001',
        first_name: 'Alex',
        last_name: 'Santos',
      },
    ],
    total: 1,
  });
  mocks.getTeacherLoadPolicy.mockResolvedValue({
    policy_uuid: '50000000-0000-4000-8000-000000000001',
    code: 'deped_do_005_2024',
    title: 'DepEd public-school teacher workload under DO 005, s. 2024',
    policy_applies: true,
    ordinary_daily_minutes: 360,
    ordinary_weekly_minutes: 1800,
    overload_daily_ceiling_minutes: 480,
    overload_weekly_ceiling_minutes: 2400,
    workday_minutes: 480,
    class_advising_daily_minutes: 60,
    source_reference: 'DepEd Order No. 005, s. 2024',
    source_url: 'https://www.deped.gov.ph/example.pdf',
    implementation_source_url: 'https://www.deped.gov.ph/example-implementation.pdf',
    reviewed_on: '2026-12-02',
    effective_from: '2024-04-29',
  });
  mocks.getReadiness.mockResolvedValue([]);
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('SchedulingInputsPage teacher workload policy', () => {
  it('shows accessible overload authorization feedback before submission', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const loadButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Load limits'));
    if (!loadButton) throw new Error('Load limits button was not found.');
    await loadButton.trigger('click');

    await wrapper.get('#teacher-load-teacher').setValue('40000000-0000-4000-8000-000000000001');
    await wrapper.get('#teacher-max-daily-minutes').setValue(420);
    await wrapper.get('#teacher-max-weekly-minutes').setValue(2100);
    await wrapper.get('[data-test="drawer"] form').trigger('submit');
    await flushPromises();
    await vi.waitFor(() =>
      expect(wrapper.find('#teacher-overload-authorization-reference-error').exists()).toBe(true),
    );

    const authorization = wrapper.get('#teacher-overload-authorization-reference');
    expect(authorization.attributes()).toMatchObject({
      'aria-invalid': 'true',
      'aria-describedby': 'teacher-overload-authorization-reference-error',
    });
    expect(wrapper.get('#teacher-overload-authorization-reference-error').text()).toBe(
      'Enter the approved overload authorization reference',
    );
    expect(mocks.saveTeacherLoad).not.toHaveBeenCalled();
  });
});

describe('SchedulingInputsPage teacher availability', () => {
  it('groups availability windows behind an accessible teacher toggle', async () => {
    mocks.listAvailability.mockResolvedValue([
      {
        uuid: '60000000-0000-4000-8000-000000000001',
        school_uuid: '10000000-0000-4000-8000-000000000001',
        academic_term_uuid: '30000000-0000-4000-8000-000000000001',
        teacher_uuid: '40000000-0000-4000-8000-000000000001',
        teacher_name: 'Alex Santos',
        day_of_week: 2,
        starts_at_minute: 420,
        ends_at_minute: 1020,
        availability_type: 'available',
        note: null,
      },
      {
        uuid: '60000000-0000-4000-8000-000000000002',
        school_uuid: '10000000-0000-4000-8000-000000000001',
        academic_term_uuid: '30000000-0000-4000-8000-000000000001',
        teacher_uuid: '40000000-0000-4000-8000-000000000001',
        teacher_name: 'Alex Santos',
        day_of_week: 1,
        starts_at_minute: 420,
        ends_at_minute: 720,
        availability_type: 'preferred',
        note: null,
      },
    ]);
    const wrapper = mountPage('availability');
    await flushPromises();

    const toggle = wrapper.get('button[aria-label="Show availability for Alex Santos"]');
    expect(toggle.attributes('aria-expanded')).toBe('false');
    expect(wrapper.text()).toContain('2 windows · 1 available · 1 preferred');
    expect(wrapper.text()).not.toContain('Monday');

    await toggle.trigger('click');
    expect(toggle.attributes('aria-expanded')).toBe('true');
    expect(toggle.attributes('aria-label')).toBe('Hide availability for Alex Santos');
    expect(wrapper.text()).toContain('Monday');
    expect(wrapper.text()).toContain('Tuesday');
    expect(wrapper.findAll('tbody tr')).toHaveLength(3);

    await toggle.trigger('click');
    expect(wrapper.text()).not.toContain('Monday');
    expect(wrapper.findAll('tbody tr')).toHaveLength(1);
  });
});

describe('SchedulingInputsPage teaching assignments', () => {
  it('shows a duplicate subject and class target before submission', async () => {
    const subjectUuid = '70000000-0000-4000-8000-000000000001';
    const targetUuid = '80000000-0000-4000-8000-000000000001';
    mocks.listAssignments.mockResolvedValue([
      {
        uuid: '90000000-0000-4000-8000-000000000001',
        school_uuid: '10000000-0000-4000-8000-000000000001',
        academic_term_uuid: '30000000-0000-4000-8000-000000000001',
        teacher_uuid: '40000000-0000-4000-8000-000000000001',
        teacher_name: 'Alex Santos',
        subject_uuid: subjectUuid,
        subject_code: 'MATH7',
        subject_name: 'Mathematics 7',
        target_type: 'section',
        target_uuid: targetUuid,
        target_name: 'Grade 7 - A',
        meetings_per_week: 5,
        meeting_duration_minutes: 45,
        required_instructional_minutes: 225,
        consecutive_periods: 1,
        required_room_type: null,
        preferred_room_uuid: null,
        preferred_room_name: null,
        is_locked: false,
      },
    ]);
    mocks.listSubjects.mockResolvedValue({
      items: [
        {
          uuid: subjectUuid,
          school_uuid: '10000000-0000-4000-8000-000000000001',
          department_uuid: null,
          code: 'MATH7',
          name: 'Mathematics 7',
          required_room_type: null,
          color: '#4f46e5',
          is_active: true,
        },
      ],
      total: 1,
    });
    mocks.listSections.mockResolvedValue({
      items: [
        {
          uuid: targetUuid,
          school_uuid: '10000000-0000-4000-8000-000000000001',
          school_year_uuid: '20000000-0000-4000-8000-000000000001',
          code: '7-A',
          name: 'Grade 7 - A',
          grade_level: 7,
          grade_level_uuid: '50000000-0000-4000-8000-000000000001',
          student_count: 30,
          is_active: true,
        },
      ],
      total: 1,
    });

    const wrapper = mountPage();
    await flushPromises();
    const addButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Add teaching assignment'));
    if (!addButton) throw new Error('Add teaching assignment button was not found.');
    await addButton.trigger('click');

    const selects = wrapper.findAll('[data-test="drawer"] select');
    const subjectSelect = selects[1];
    const targetSelect = selects[3];
    if (!subjectSelect || !targetSelect) throw new Error('Assignment selectors were not rendered.');
    await subjectSelect.setValue(subjectUuid);
    await targetSelect.setValue(targetUuid);

    expect(wrapper.text()).toContain(
      'MATH7 is already assigned to Grade 7 - A in this academic term.',
    );
  });

  it('shows saved-term readiness diagnostics in the assignment drawer', async () => {
    mocks.getReadiness.mockResolvedValue([
      {
        code: 'no_instructional_slots',
        severity: 'error',
        entity_type: 'academic_term',
        entity_uuid: '30000000-0000-4000-8000-000000000001',
        message: 'Add instructional time slots to an active shift.',
      },
    ]);

    const wrapper = mountPage();
    await flushPromises();
    const addButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Add teaching assignment'));
    if (!addButton) throw new Error('Add teaching assignment button was not found.');
    await addButton.trigger('click');
    await flushPromises();

    expect(wrapper.get('#assignment-readiness-heading').text()).toBe('Scheduling readiness');
    expect(wrapper.text()).toContain('Add instructional time slots to an active shift.');
    expect(wrapper.text()).toContain('Blocking:');
  });

  it('hides the readiness panel when there are no relevant issues', async () => {
    const wrapper = mountPage();
    await flushPromises();
    const addButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Add teaching assignment'));
    if (!addButton) throw new Error('Add teaching assignment button was not found.');
    await addButton.trigger('click');
    await flushPromises();

    expect(wrapper.find('#assignment-readiness-heading').exists()).toBe(false);
    expect(wrapper.text()).not.toContain('No relevant saved-term readiness issues are reported.');
  });
});
