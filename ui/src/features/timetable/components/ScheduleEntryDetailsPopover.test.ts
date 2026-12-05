import { flushPromises, mount } from '@vue/test-utils';
import { afterEach, describe, expect, it } from 'vitest';
import type { ScheduleEntryDisplay } from '../lib/scheduleEntry';
import ScheduleEntryDetailsPopover from './ScheduleEntryDetailsPopover.vue';

const entry: ScheduleEntryDisplay = {
  entry_uuid: '10000000-0000-4000-8000-000000000001',
  assignment_uuid: '20000000-0000-4000-8000-000000000001',
  meeting_index: 0,
  teacher_uuid: '30000000-0000-4000-8000-000000000001',
  subject_uuid: '35000000-0000-4000-8000-000000000001',
  subject_code: 'ENG101',
  subject_name: 'English 101',
  target_uuid: '40000000-0000-4000-8000-000000000001',
  target_name: 'Grade 7 - A',
  teacher_name: 'Leny Belsanda',
  room_name: 'Room 1',
  room_uuid: '50000000-0000-4000-8000-000000000001',
  time_slot_uuid: '60000000-0000-4000-8000-000000000001',
  day_of_week: 1,
  starts_at_minute: 420,
  ends_at_minute: 480,
  is_locked: false,
};

afterEach(() => {
  document.body.innerHTML = '';
});

describe('ScheduleEntryDetailsPopover', () => {
  it('opens full schedule details from the keyboard-accessible trigger', async () => {
    const wrapper = mount(ScheduleEntryDetailsPopover, {
      attachTo: document.body,
      props: { entry, subjectColor: '#4f46e5' },
      slots: { default: () => 'English 101' },
    });

    const trigger = wrapper.get(
      'button[aria-label="View details for English 101 and Grade 7 - A"]',
    );
    await trigger.trigger('click');
    await flushPromises();

    const dialog = document.body.querySelector<HTMLElement>('[role="dialog"]');
    expect(dialog?.textContent).toContain('ENG101');
    expect(dialog?.textContent).toContain('English 101');
    expect(dialog?.textContent).toContain('Leny Belsanda');
    expect(dialog?.textContent).toContain('Room 1');
    expect(dialog?.querySelectorAll('img[title="Leny Belsanda profile photo"]')).toHaveLength(1);
    expect(trigger.attributes('aria-expanded')).toBe('true');

    const close = dialog?.querySelector<HTMLButtonElement>(
      'button[aria-label="Close schedule details"]',
    );
    close?.click();
    await flushPromises();
    expect(document.body.querySelector('[role="dialog"]')).toBeNull();

    wrapper.unmount();
  });
});
