import { flushPromises, mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import type { ScheduleEntryDisplay } from '../lib/scheduleEntry';
import ScheduleEntryCard from './ScheduleEntryCard.vue';

const entry: ScheduleEntryDisplay = {
  entry_uuid: '10000000-0000-4000-8000-000000000001',
  assignment_uuid: '20000000-0000-4000-8000-000000000001',
  meeting_index: 0,
  teacher_uuid: '30000000-0000-4000-8000-000000000001',
  subject_uuid: '35000000-0000-4000-8000-000000000001',
  subject_code: 'ENG101',
  subject_name: 'English 101',
  target_uuid: '40000000-0000-4000-8000-000000000001',
  target_name: 'Mars',
  teacher_name: 'Leny Belsanda',
  room_name: 'Room 1',
  room_uuid: '50000000-0000-4000-8000-000000000001',
  time_slot_uuid: '60000000-0000-4000-8000-000000000001',
  day_of_week: 1,
  starts_at_minute: 420,
  ends_at_minute: 480,
  is_locked: false,
};

describe('ScheduleEntryCard', () => {
  it('marks a blocking meeting with text and an accessible label', () => {
    const wrapper = mount(ScheduleEntryCard, {
      props: { entry, canEdit: true, subjectColor: '#1D4ED8', blocking: true },
    });

    expect(wrapper.text()).toContain('Blocking conflict');
    expect(wrapper.get('article').attributes('aria-label')).toBe(
      'Blocking conflict: English 101 for Mars',
    );
    expect(wrapper.get('article').classes()).toContain('ring-2');
  });

  it('shows the specific blocking reason when one is provided', () => {
    const wrapper = mount(ScheduleEntryCard, {
      props: {
        entry,
        canEdit: true,
        subjectColor: '#1D4ED8',
        blocking: true,
        blockingReason: 'Section conflict',
      },
    });

    expect(wrapper.text()).toContain('Section conflict');
    expect(wrapper.get('article').attributes('aria-label')).toBe(
      'Section conflict: English 101 for Mars',
    );
  });

  it('exposes a keyboard-operable action menu for move and swap', async () => {
    const wrapper = mount(ScheduleEntryCard, {
      props: { entry, canEdit: true, subjectColor: '#1D4ED8', blocking: false },
    });

    expect(wrapper.get('article').attributes('style')).toContain('--subject-color: #1D4ED8');
    const mainRow = wrapper.get('[data-test="schedule-entry-main"]');
    const actions = mainRow.get('[data-test="schedule-entry-actions"]');
    expect(actions.get('button[aria-haspopup="menu"]').attributes('aria-label')).toBe(
      'Actions for English 101 for Mars',
    );
    expect(actions.get('button[aria-haspopup="menu"]').attributes('aria-expanded')).toBe('false');

    await actions.get('button[aria-haspopup="menu"]').trigger('click');

    expect(document.body.querySelector('[role="menuitem"][aria-label="Move"]')).not.toBeNull();
    expect(document.body.querySelector('[role="menuitem"][aria-label="Swap"]')).not.toBeNull();
  });

  it('shows the signed teacher photo and retains a default fallback', () => {
    const signedPhoto = mount(ScheduleEntryCard, {
      props: {
        entry,
        canEdit: false,
        subjectColor: '#1D4ED8',
        blocking: false,
        teacherPhotoUrl: 'https://example.test/signed-teacher-photo',
      },
    });
    const defaultPhoto = mount(ScheduleEntryCard, {
      props: { entry, canEdit: false, subjectColor: '#1D4ED8', blocking: false },
    });

    expect(signedPhoto.get('img[title="Leny Belsanda profile photo"]').attributes('src')).toBe(
      'https://example.test/signed-teacher-photo',
    );
    expect(defaultPhoto.get('img[title="Leny Belsanda profile photo"]').attributes('src')).toBe(
      '/default-teacher-avatar.svg',
    );
  });

  it('places the teacher photo above the subject code and section details', () => {
    const wrapper = mount(ScheduleEntryCard, {
      props: { entry, canEdit: false, subjectColor: '#1D4ED8', blocking: false },
    });

    const mainRow = wrapper.get('[data-test="schedule-entry-main"]');
    const avatar = mainRow.get('[data-test="schedule-entry-teacher-avatar"]');
    const subjectDetails = mainRow.get('[data-test="schedule-entry-subject-details"]');
    const section = mainRow.get('[data-test="schedule-entry-section"]');
    const teacherDetails = mainRow.get('[data-test="schedule-entry-teacher-details"]');

    expect(mainRow.element.firstElementChild).toBe(avatar.element);
    expect(mainRow.classes()).toContain('flex');
    expect(mainRow.classes()).toContain('flex-col');
    expect(mainRow.classes()).toContain('items-center');
    expect(mainRow.classes()).toContain('text-center');
    expect(avatar.classes()).toContain('size-11');
    expect(subjectDetails.classes()).toContain('min-w-0');
    expect(subjectDetails.classes()).toContain('text-center');
    expect(section.classes()).toContain('font-medium');
    expect(section.classes()).toContain('text-slate-700');
    expect(teacherDetails.classes()).toContain('font-medium');
    expect(teacherDetails.classes()).toContain('text-slate-700');
    expect(teacherDetails.classes()).toContain('text-center');
    expect(teacherDetails.text()).toContain('Leny Belsanda');
    expect(mainRow.get('[data-test="schedule-entry-subject-code"]').text()).toBe('ENG101');
    expect(mainRow.text()).toContain('Mars');
  });

  it('supports compact cards for cells with multiple schedules', () => {
    const wrapper = mount(ScheduleEntryCard, {
      props: { entry, canEdit: true, subjectColor: '#1D4ED8', blocking: false, compact: true },
    });

    expect(wrapper.get('article').classes()).toContain('schedule-entry-card--compact');
    expect(wrapper.get('[data-test="schedule-entry-teacher-avatar"]').classes()).toContain(
      'size-11',
    );
    expect(wrapper.get('[data-test="schedule-entry-actions"] button').classes()).toContain(
      'size-6',
    );
  });

  it('opens schedule details when the card body is clicked', async () => {
    const wrapper = mount(ScheduleEntryCard, {
      attachTo: document.body,
      props: { entry, canEdit: false, subjectColor: '#1D4ED8', blocking: false },
    });

    await wrapper.get('[data-test="schedule-entry-teacher-details"]').trigger('click');
    await flushPromises();

    expect(document.body.querySelector('[role="dialog"]')).not.toBeNull();
    wrapper.unmount();
  });
});
