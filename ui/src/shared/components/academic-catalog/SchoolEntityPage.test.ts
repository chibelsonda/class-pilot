import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { createPinia } from 'pinia';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useContextStore } from '@/features/settings/stores/context';

const mocks = vi.hoisted(() => ({
  listResources: vi.fn(),
  listAllSubjectColors: vi.fn(),
  listGradeLevels: vi.fn(),
  saveResource: vi.fn(),
}));
vi.mock('@/features/academic-config/services/configurationApi', () => ({
  listGradeLevels: mocks.listGradeLevels,
}));

vi.mock('@/shared/composables/useToast', () => ({
  useToast: () => ({ success: vi.fn() }),
}));
vi.mock('@/shared/composables/useConfirmationDialog', () => ({
  useConfirmationDialog: () => ({ requestConfirmation: vi.fn() }),
}));
vi.mock('@/shared/academic-catalog/resourcesService', () => ({
  archiveResource: vi.fn(),
  isRoom: (resource: object) => 'room_type' in resource,
  isSection: (resource: object) => 'grade_level' in resource,
  isSubject: (resource: object) => 'color' in resource,
  listAllSubjectColors: mocks.listAllSubjectColors,
  listResources: mocks.listResources,
  saveResource: mocks.saveResource,
}));

import SchoolEntityPage from './SchoolEntityPage.vue';

const mounted: Array<{ wrapper: VueWrapper; queryClient: QueryClient }> = [];

function mountPage(kind: 'subjects' | 'rooms' | 'sections'): VueWrapper {
  const pinia = createPinia();
  const context = useContextStore(pinia);
  context.schools = [
    {
      school_uuid: '10000000-0000-4000-8000-000000000001',
      membership_uuid: '10000000-0000-4000-8000-000000000002',
      name: 'Testing School',
      school_code: 'TEST',
      timezone: 'Asia/Manila',
      role_codes: ['school_administrator'],
      school_year_uuid: '10000000-0000-4000-8000-000000000003',
      school_year_name: 'SY 2026–2027',
      academic_term_uuid: '10000000-0000-4000-8000-000000000004',
      academic_term_name: 'First Semester',
    },
  ];
  context.selectSchool('10000000-0000-4000-8000-000000000001');

  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } },
  });
  const wrapper = mount(SchoolEntityPage, {
    props: { kind },
    global: {
      plugins: [pinia, [VueQueryPlugin, { queryClient }]],
      stubs: {
        RouterLink: {
          props: ['to'],
          template:
            '<a :data-route="to.name" :data-view="to.query.view" :data-resource="to.query.resource"><slot /></a>',
        },
        FormDrawer: {
          props: ['open', 'title', 'description', 'closeDisabled'],
          emits: ['close'],
          template: '<aside v-if="open" data-test="drawer"><slot/></aside>',
        },
      },
    },
  });
  mounted.push({ wrapper, queryClient });
  return wrapper;
}

beforeEach(() => {
  for (const mock of Object.values(mocks)) mock.mockReset();
  mocks.listResources.mockResolvedValue({ items: [], total: 0 });
  mocks.listAllSubjectColors.mockResolvedValue([]);
  mocks.listGradeLevels.mockResolvedValue([]);
});

afterEach(() => {
  for (const item of mounted.splice(0)) {
    item.wrapper.unmount();
    item.queryClient.clear();
  }
});

describe('school entity page business codes', () => {
  it.each([
    ['subjects', 'Science and Technology', 'SCIENCE-AND-TECHNOLOGY'],
    ['rooms', 'Innovation Laboratory', 'INNOVATION-LABORATORY'],
  ] as const)('suggests an editable code for new %s', async (kind, name, expectedCode) => {
    const wrapper = mountPage(kind);
    await flushPromises();

    const addButton = wrapper
      .findAll('button')
      .find((button) => button.text().toLowerCase().startsWith('add '));
    if (!addButton) throw new Error(`Add ${kind} button was not found.`);
    await addButton.trigger('click');
    await flushPromises();

    await wrapper.get('#resource-name').setValue(name);
    await flushPromises();
    expect((wrapper.get('#resource-code').element as HTMLInputElement).value).toBe(expectedCode);

    await wrapper.get('#resource-code').setValue('CUSTOM-CODE');
    await wrapper.get('#resource-name').setValue(`${name} Updated`);
    await flushPromises();
    expect((wrapper.get('#resource-code').element as HTMLInputElement).value).toBe('CUSTOM-CODE');
  });

  it('links a classroom to its UUID-only schedule view', async () => {
    const roomUuid = '50000000-0000-4000-8000-000000000001';
    mocks.listResources.mockResolvedValue({
      items: [
        {
          uuid: roomUuid,
          school_uuid: '10000000-0000-4000-8000-000000000001',
          code: 'ROOM-1',
          name: 'Room 1',
          room_type: 'regular',
          capacity: 40,
          is_active: true,
        },
      ],
      total: 1,
    });

    const wrapper = mountPage('rooms');
    await flushPromises();

    await wrapper.get('button[aria-label="Actions for Room 1"]').trigger('click');
    await flushPromises();

    const link = document.body.querySelector<HTMLAnchorElement>('[data-route="schedule-views"]');
    expect(link?.dataset.view).toBe('room');
    expect(link?.dataset.resource).toBe(roomUuid);
    expect(link?.getAttribute('aria-label')).toBe('View schedule for Room 1');
    expect(link?.textContent).toContain('View schedule');
    expect(link?.querySelector('svg')).not.toBeNull();
  });

  it('offers active catalog grades and submits the selected UUID for a section', async () => {
    const gradeUuid = '50000000-0000-4000-8000-000000000008';
    mocks.listGradeLevels.mockResolvedValue([
      { uuid: gradeUuid, label: 'Eighth Grade', is_active: true },
      { uuid: '50000000-0000-4000-8000-000000000009', label: 'Old Grade', is_active: false },
    ]);
    mocks.saveResource.mockResolvedValue({});
    const wrapper = mountPage('sections');
    await flushPromises();

    await wrapper.get('button').trigger('click');
    await flushPromises();
    const grade = wrapper.get('#section-grade-level');
    expect(grade.text()).toContain('Eighth Grade');
    expect(grade.text()).not.toContain('Old Grade');
    await wrapper.get('#resource-name').setValue('Acacia');
    await grade.setValue(gradeUuid);
    await wrapper.get('form').trigger('submit');
    await vi.waitFor(() =>
      expect(mocks.saveResource).toHaveBeenCalledWith(
        '10000000-0000-4000-8000-000000000001',
        '10000000-0000-4000-8000-000000000003',
        null,
        expect.objectContaining({ grade_level_uuid: gradeUuid }),
      ),
    );
  });

  it('marks the color field invalid when a concurrent subject save claims its suggestion', async () => {
    mocks.saveResource.mockRejectedValue({
      message: 'Subject display color is already used by another active subject',
    });

    const wrapper = mountPage('subjects');
    await flushPromises();

    const addButton = wrapper
      .findAll('button')
      .find((button) => button.text().toLowerCase().startsWith('add '));
    if (!addButton) throw new Error('Add subject button was not found.');
    await addButton.trigger('click');
    await flushPromises();

    await wrapper.get('#resource-name').setValue('Arts');
    await wrapper.get('form').trigger('submit');
    await vi.waitFor(() => expect(mocks.saveResource).toHaveBeenCalledOnce());
    await flushPromises();

    expect(wrapper.text()).toContain(
      'Another subject began using this color. Choose another color.',
    );
    expect(wrapper.get('input[type="color"]').attributes('aria-invalid')).toBe('true');
  });
});
