import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { createPinia } from 'pinia';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useContextStore } from '@/features/settings/stores/context';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const schoolYearUuid = '20000000-0000-4000-8000-000000000001';
const termUuid = '30000000-0000-4000-8000-000000000001';
const versionUuid = '40000000-0000-4000-8000-000000000001';
const teacherUuid = '50000000-0000-4000-8000-000000000001';
const otherTeacherUuid = '50000000-0000-4000-8000-000000000002';
const sectionUuid = '60000000-0000-4000-8000-000000000001';
const roomUuid = '70000000-0000-4000-8000-000000000001';

const mocks = vi.hoisted(() => ({
  route: {
    query: {
      view: 'teacher',
      resource: '50000000-0000-4000-8000-000000000002',
    },
  },
  replace: vi.fn(),
  getScheduleEntries: vi.fn(),
  listScheduleVersions: vi.fn(),
  listAllSubjects: vi.fn(),
  listScheduleViewOptions: vi.fn(),
  listConfiguredTermTimeSlots: vi.fn(),
  teacherPhotoUrlFor: vi.fn(),
  buildScheduleExcelXml: vi.fn(() => 'excel-workbook'),
  downloadReportFile: vi.fn(),
}));

vi.mock('vue-router', () => ({
  useRoute: () => mocks.route,
  useRouter: () => ({ replace: mocks.replace }),
}));
vi.mock('@/features/scheduler/services/scheduleService', () => ({
  getScheduleEntries: mocks.getScheduleEntries,
  listScheduleVersions: mocks.listScheduleVersions,
}));
vi.mock('@/features/subjects/services/subjectsApi', () => ({
  listAllSubjects: mocks.listAllSubjects,
}));
vi.mock('../services/scheduleViewOptions', () => ({
  listScheduleViewOptions: mocks.listScheduleViewOptions,
}));
vi.mock('@/features/timetable/services/reporting', () => ({
  buildScheduleExcelXml: mocks.buildScheduleExcelXml,
  downloadReportFile: mocks.downloadReportFile,
  printSchedule: vi.fn(),
}));
vi.mock('@/features/timetable/services/timetableTimeSlots', () => ({
  listConfiguredTermTimeSlots: mocks.listConfiguredTermTimeSlots,
}));
vi.mock('@/features/teachers/composables/useTeacherPhotoUrls', () => ({
  useTeacherPhotoUrls: () => ({ teacherPhotoUrlFor: mocks.teacherPhotoUrlFor }),
}));

import ScheduleViewsPage from './ScheduleViewsPage.vue';

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(): VueWrapper {
  const pinia = createPinia();
  const context = useContextStore(pinia);
  context.schools = [
    {
      school_uuid: schoolUuid,
      membership_uuid: '80000000-0000-4000-8000-000000000001',
      name: 'Testing School',
      school_code: 'TEST',
      timezone: 'Asia/Manila',
      role_codes: ['school_scheduler'],
      school_year_uuid: schoolYearUuid,
      school_year_name: 'SY 2026–2027',
      academic_term_uuid: termUuid,
      academic_term_name: 'First Semester',
    },
  ];
  context.selectSchool(schoolUuid);

  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(ScheduleViewsPage, {
    global: { plugins: [pinia, [VueQueryPlugin, { queryClient }]] },
  });
  mounted.push({ wrapper, queryClient });
  return wrapper;
}

beforeEach(() => {
  for (const mock of Object.values(mocks)) {
    if (typeof mock === 'function' && 'mockReset' in mock) mock.mockReset();
  }
  mocks.buildScheduleExcelXml.mockReturnValue('excel-workbook');
  mocks.replace.mockResolvedValue(undefined);
  mocks.teacherPhotoUrlFor.mockImplementation((uuid: string) =>
    uuid === otherTeacherUuid ? 'https://example.test/bea-photo' : null,
  );
  mocks.listScheduleVersions.mockResolvedValue([
    {
      version_uuid: versionUuid,
      version_number: 2,
      status: 'draft',
      revision: 1,
      seed: 2026,
      entry_count: 2,
      created_at: '2026-12-02T00:00:00.000Z',
      published_at: null,
    },
  ]);
  mocks.listAllSubjects.mockResolvedValue([
    { uuid: '92000000-0000-4000-8000-000000000001', color: '#1D4ED8' },
    { uuid: '92000000-0000-4000-8000-000000000002', color: '#B91C1C' },
  ]);
  mocks.listConfiguredTermTimeSlots.mockResolvedValue([
    {
      uuid: '94000000-0000-4000-8000-000000000001',
      school_uuid: schoolUuid,
      shift_uuid: '95000000-0000-4000-8000-000000000001',
      day_of_week: 1,
      sequence: 1,
      label: 'Period 1',
      starts_at_minute: 420,
      ends_at_minute: 480,
      slot_type: 'instructional',
      is_active: true,
    },
    {
      uuid: '94000000-0000-4000-8000-000000000002',
      school_uuid: schoolUuid,
      shift_uuid: '95000000-0000-4000-8000-000000000001',
      day_of_week: 1,
      sequence: 2,
      label: 'Period 2',
      starts_at_minute: 480,
      ends_at_minute: 540,
      slot_type: 'instructional',
      is_active: true,
    },
    {
      uuid: '94000000-0000-4000-8000-000000000003',
      school_uuid: schoolUuid,
      shift_uuid: '95000000-0000-4000-8000-000000000001',
      day_of_week: 1,
      sequence: 3,
      label: 'Period 3',
      starts_at_minute: 540,
      ends_at_minute: 600,
      slot_type: 'instructional',
      is_active: true,
    },
  ]);
  mocks.listScheduleViewOptions.mockImplementation((kind: string) => {
    if (kind === 'room')
      return Promise.resolve([{ uuid: roomUuid, label: 'Room 1', detail: 'ROOM-1 · Regular' }]);
    if (kind === 'section')
      return Promise.resolve([{ uuid: sectionUuid, label: 'Mars', detail: 'MARS · Grade 7' }]);
    return Promise.resolve([
      { uuid: teacherUuid, label: 'Alex Santos', detail: 'Employee T-001' },
      { uuid: otherTeacherUuid, label: 'Bea Reyes', detail: 'Employee T-002' },
    ]);
  });
  mocks.getScheduleEntries.mockResolvedValue([
    {
      entry_uuid: '90000000-0000-4000-8000-000000000001',
      assignment_uuid: '91000000-0000-4000-8000-000000000001',
      meeting_index: 1,
      teacher_uuid: teacherUuid,
      teacher_name: 'Alex Santos',
      subject_uuid: '92000000-0000-4000-8000-000000000001',
      subject_code: 'MATH7',
      subject_name: 'Mathematics',
      target_uuid: sectionUuid,
      target_name: 'Mars',
      room_uuid: roomUuid,
      room_name: 'Room 1',
      time_slot_uuid: '93000000-0000-4000-8000-000000000001',
      day_of_week: 1,
      starts_at_minute: 420,
      ends_at_minute: 480,
      is_locked: false,
    },
    {
      entry_uuid: '90000000-0000-4000-8000-000000000002',
      assignment_uuid: '91000000-0000-4000-8000-000000000002',
      meeting_index: 1,
      teacher_uuid: otherTeacherUuid,
      teacher_name: 'Bea Reyes',
      subject_uuid: '92000000-0000-4000-8000-000000000002',
      subject_code: 'ENG7',
      subject_name: 'English',
      target_uuid: sectionUuid,
      target_name: 'Mars',
      room_uuid: '70000000-0000-4000-8000-000000000002',
      room_name: 'Room 2',
      time_slot_uuid: '93000000-0000-4000-8000-000000000002',
      day_of_week: 2,
      starts_at_minute: 480,
      ends_at_minute: 540,
      is_locked: false,
    },
  ]);
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('ScheduleViewsPage', () => {
  it('opens a UUID-linked non-first teacher and shows only that teacher schedule', async () => {
    const wrapper = mountPage();
    await flushPromises();

    expect(wrapper.text()).toContain('Bea Reyes');
    expect(wrapper.text()).toContain('ENG7');
    expect(wrapper.text()).not.toContain('Mathematics');
    expect(wrapper.text()).toContain('9:00 AM');
    expect(wrapper.text()).not.toContain('to 9:00 AM');
    const timeLabels = wrapper.findAll('.timetable-timeline-label');
    expect(timeLabels[0]?.text()).toBe('7:00 AM');
    expect(timeLabels[1]?.text()).toBe('7:15 AM');
    expect(timeLabels[3]?.text()).toBe('7:45 AM');
    expect(timeLabels[4]?.text()).toBe('8:00 AM');
    expect(timeLabels[0]?.classes()).toContain('timetable-timeline-label--first');
    expect(timeLabels.at(-1)?.classes()).toContain('timetable-timeline-label--last');
    expect(wrapper.get('[role="grid"]').attributes('aria-label')).toContain(
      'Scroll to view additional times and days',
    );
    expect(wrapper.get('[role="region"][tabindex="0"]').attributes('aria-label')).toContain(
      'Scroll to view additional times and days',
    );
    expect(wrapper.text()).toContain('60');
    expect(wrapper.get('article[style]').attributes('style')).toContain('--subject-color: #B91C1C');
    expect(wrapper.get('img[title="Bea Reyes profile photo"]').attributes('src')).toBe(
      'https://example.test/bea-photo',
    );
    expect(wrapper.text()).not.toContain('Export CSV');
    expect(wrapper.text()).not.toContain('Export PDF');
    expect(wrapper.text()).toContain('Export Excel');
    expect(wrapper.text()).toContain('Print');
  });

  it('switches to a room view without exposing internal identifiers', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const roomButton = wrapper.findAll('button').find((button) => button.text() === 'Rooms');
    await roomButton?.trigger('click');
    await flushPromises();

    expect(mocks.listScheduleViewOptions).toHaveBeenLastCalledWith(
      'room',
      schoolUuid,
      schoolYearUuid,
    );
    expect(wrapper.text()).toContain('Room 1');
    expect(wrapper.text()).toContain('MATH7');
    expect(JSON.stringify(mocks.replace.mock.calls)).not.toContain('room_id');
  });

  it('exports a formatted Excel workbook with school and selected-view details', async () => {
    const wrapper = mountPage();
    await flushPromises();

    const exportButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Export Excel'));
    await exportButton?.trigger('click');

    expect(mocks.buildScheduleExcelXml).toHaveBeenCalledWith(
      [expect.objectContaining({ teacher_uuid: otherTeacherUuid, subject_name: 'English' })],
      expect.objectContaining({
        schoolName: 'Testing School',
        schoolCode: 'TEST',
        schoolYearName: 'SY 2026–2027',
        termName: 'First Semester',
        versionLabel: 'Version 2',
        versionStatus: 'draft',
        revision: 1,
        viewLabel: 'Teacher',
        resourceName: 'Bea Reyes',
        resourceDetail: 'Employee T-002',
      }),
    );
    expect(mocks.downloadReportFile).toHaveBeenCalledWith(
      expect.stringContaining('teacher-bea-reyes-v2.xls'),
      'excel-workbook',
      'application/vnd.ms-excel;charset=utf-8',
    );
  });
});
