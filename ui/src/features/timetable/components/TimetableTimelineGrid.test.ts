import { mount } from '@vue/test-utils';
import { describe, expect, it, vi } from 'vitest';
import type { ScheduleEntryDisplay } from '../lib/scheduleEntry';
import TimetableTimelineGrid from './TimetableTimelineGrid.vue';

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

function mountGrid() {
  return mount(TimetableTimelineGrid, {
    props: {
      entries: [entry],
      days: [{ value: 1, label: 'Monday' }],
      configuredSlots: [entry],
      subjectColorByUuid: new Map([[entry.subject_uuid, '#4f46e5']]),
      teacherPhotoUrlFor: () => null,
      canEdit: false,
      gridLabel: 'Weekly timetable',
    },
  });
}

describe('TimetableTimelineGrid', () => {
  it.each([true, false])(
    'aligns mixed meeting durations with the time axis (compact: %s)',
    async (compact) => {
      const wrapper = mountGrid();
      await wrapper.setProps({
        days: [
          { value: 1, label: 'Monday' },
          { value: 2, label: 'Tuesday' },
        ],
        compact,
        entries: [
          { ...entry, starts_at_minute: 840, ends_at_minute: 885 },
          {
            ...entry,
            entry_uuid: '10000000-0000-4000-8000-000000000002',
            day_of_week: 2,
            starts_at_minute: 840,
            ends_at_minute: 900,
          },
          {
            ...entry,
            entry_uuid: '10000000-0000-4000-8000-000000000003',
            day_of_week: 2,
            starts_at_minute: 900,
            ends_at_minute: 945,
          },
        ],
      });

      const timeOffset = (time: string): number => {
        const label = wrapper
          .findAll<HTMLElement>('.timetable-timeline-label')
          .find((item) => item.text() === time);
        if (!label) throw new Error(`Time label ${time} not found`);
        return Number.parseFloat(label.element.style.top);
      };
      const mondayCard = wrapper.get<HTMLElement>('[aria-label="Monday schedule"] article').element;
      const [hourCard, nextCard] = wrapper
        .findAll<HTMLElement>('[aria-label="Tuesday schedule"] article')
        .map(({ element }) => element);
      if (!hourCard || !nextCard) throw new Error('Expected two Tuesday meetings');

      const start = timeOffset('2:00 PM');
      const end = timeOffset('3:00 PM');
      expect(Number.parseFloat(hourCard.style.top)).toBeCloseTo(start);
      expect(Number.parseFloat(hourCard.style.height)).toBeCloseTo(end - start);
      expect(Number.parseFloat(mondayCard.style.height)).toBeCloseTo(timeOffset('2:45 PM') - start);
      expect(Number.parseFloat(nextCard.style.top)).toBeCloseTo(end);
      expect(hourCard.style.left).toBe(nextCard.style.left);
      wrapper.unmount();
    },
  );

  it('scrolls horizontally and vertically while dragging the grid surface', async () => {
    const wrapper = mountGrid();
    const region = wrapper.get('[role="region"]');
    const element = region.element as HTMLElement;
    const setPointerCapture = vi.fn();
    const releasePointerCapture = vi.fn();

    Object.defineProperties(element, {
      setPointerCapture: { value: setPointerCapture },
      hasPointerCapture: { value: () => true },
      releasePointerCapture: { value: releasePointerCapture },
    });
    element.scrollLeft = 120;
    element.scrollTop = 80;

    await region.trigger('pointerdown', {
      button: 0,
      clientX: 100,
      clientY: 100,
      pointerId: 1,
      pointerType: 'mouse',
    });
    await region.trigger('pointermove', {
      clientX: 70,
      clientY: 60,
      pointerId: 1,
      pointerType: 'mouse',
    });

    expect(element.scrollLeft).toBe(150);
    expect(element.scrollTop).toBe(120);
    expect(region.classes()).toContain('cursor-grabbing');

    await region.trigger('pointerup', { pointerId: 1, pointerType: 'mouse' });

    expect(region.classes()).toContain('cursor-grab');
    expect(releasePointerCapture).toHaveBeenCalledWith(1);
    wrapper.unmount();
  });

  it('does not start grid scrolling when pressing a schedule card', async () => {
    const wrapper = mountGrid();
    const region = wrapper.get('[role="region"]');
    const card = wrapper.get('.schedule-entry-card');
    const element = region.element as HTMLElement;

    Object.defineProperties(element, {
      setPointerCapture: { value: vi.fn() },
      hasPointerCapture: { value: () => true },
      releasePointerCapture: { value: vi.fn() },
    });

    await card.trigger('pointerdown', {
      button: 0,
      clientX: 100,
      clientY: 100,
      pointerId: 2,
      pointerType: 'mouse',
    });
    await region.trigger('pointermove', {
      clientX: 40,
      clientY: 40,
      pointerId: 2,
      pointerType: 'mouse',
    });

    expect(region.classes()).not.toContain('cursor-grabbing');
    wrapper.unmount();
  });
});
