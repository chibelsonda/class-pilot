import { flushPromises, mount } from '@vue/test-utils';
import { createPinia } from 'pinia';
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useContextStore } from '@/features/settings/stores/context';

const mocks = vi.hoisted(() => ({
  listDepartments: vi.fn(),
  listTeachers: vi.fn(),
}));

vi.mock('../services/teachersService', () => ({
  archiveTeacher: vi.fn(),
  createTeacher: vi.fn(),
  listDepartments: mocks.listDepartments,
  listTeachers: mocks.listTeachers,
  updateTeacher: vi.fn(),
}));
vi.mock('@/shared/composables/useToast', () => ({
  useToast: () => ({ success: vi.fn() }),
}));
vi.mock('@/shared/composables/useConfirmationDialog', () => ({
  useConfirmationDialog: () => ({ requestConfirmation: vi.fn() }),
}));

import TeachersPage from './TeachersPage.vue';

const queryClients: QueryClient[] = [];

beforeEach(() => {
  mocks.listDepartments.mockReset().mockResolvedValue([]);
  mocks.listTeachers.mockReset().mockResolvedValue({
    teachers: [
      {
        uuid: '50000000-0000-4000-8000-000000000001',
        school_uuid: '10000000-0000-4000-8000-000000000001',
        department_uuid: null,
        employee_number: 'T-001',
        first_name: 'Alex',
        middle_name: null,
        last_name: 'Santos',
        email: 'alex@example.test',
        photo_asset_uuid: null,
        photo_url: null,
        is_active: true,
      },
    ],
    total: 1,
  });
});

afterEach(() => {
  for (const client of queryClients.splice(0)) client.clear();
});

describe('TeachersPage', () => {
  it('links a teacher to the UUID-only schedule view', async () => {
    const pinia = createPinia();
    const context = useContextStore(pinia);
    context.schools = [
      {
        school_uuid: '10000000-0000-4000-8000-000000000001',
        membership_uuid: '20000000-0000-4000-8000-000000000001',
        name: 'Testing School',
        school_code: 'TEST',
        timezone: 'Asia/Manila',
        role_codes: ['school_administrator'],
        school_year_uuid: '30000000-0000-4000-8000-000000000001',
        school_year_name: 'SY 2026–2027',
        academic_term_uuid: '40000000-0000-4000-8000-000000000001',
        academic_term_name: 'First Semester',
      },
    ];
    context.selectSchool('10000000-0000-4000-8000-000000000001');
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    queryClients.push(queryClient);

    const wrapper = mount(TeachersPage, {
      global: {
        plugins: [pinia, [VueQueryPlugin, { queryClient }]],
        stubs: {
          RouterLink: {
            props: ['to'],
            template:
              '<a :data-route="to.name" :data-view="to.query.view" :data-resource="to.query.resource"><slot /></a>',
          },
          FormDrawer: true,
          TeacherSpecializationsDrawer: true,
          TeacherAccountLinkDrawer: true,
        },
      },
    });
    await flushPromises();

    await wrapper.get('button[aria-label="Actions for Alex Santos"]').trigger('click');
    await flushPromises();

    const link = document.body.querySelector<HTMLAnchorElement>('[data-route="schedule-views"]');
    expect(link?.dataset.view).toBe('teacher');
    expect(link?.dataset.resource).toBe('50000000-0000-4000-8000-000000000001');
    expect(link?.textContent).toContain('View schedule');
    expect(link?.querySelector('svg')).not.toBeNull();
    expect(wrapper.get('img[title="Alex Santos profile photo"]').attributes('src')).toBe(
      '/default-teacher-avatar.svg',
    );

    wrapper.unmount();
  });

  it('renders the local photo upload control', async () => {
    const pinia = createPinia();
    const context = useContextStore(pinia);
    context.schools = [
      {
        school_uuid: '10000000-0000-4000-8000-000000000001',
        membership_uuid: '20000000-0000-4000-8000-000000000001',
        name: 'Testing School',
        school_code: 'TEST',
        timezone: 'Asia/Manila',
        role_codes: ['school_administrator'],
        school_year_uuid: null,
        school_year_name: null,
        academic_term_uuid: null,
        academic_term_name: null,
      },
    ];
    context.selectSchool('10000000-0000-4000-8000-000000000001');
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    queryClients.push(queryClient);

    const wrapper = mount(TeachersPage, {
      attachTo: document.body,
      global: {
        plugins: [pinia, [VueQueryPlugin, { queryClient }]],
        stubs: {
          RouterLink: true,
          FormDrawer: {
            props: ['open'],
            template: '<aside v-if="open"><slot /></aside>',
          },
          TeacherSpecializationsDrawer: true,
          TeacherAccountLinkDrawer: true,
        },
      },
    });
    await flushPromises();

    const addButton = wrapper
      .findAll('button')
      .find((button) => button.text().includes('Add teacher'));
    expect(addButton).toBeDefined();
    await addButton?.trigger('click');

    expect(wrapper.find('#teacher-photo-input').exists()).toBe(true);
    const photoDropzone = wrapper.get(
      '[role="button"][aria-label="Choose or drop a teacher photo"]',
    );
    expect(photoDropzone.text()).toContain('Click to choose or drag and drop');

    const inputClick = vi.spyOn(HTMLInputElement.prototype, 'click');
    await photoDropzone.trigger('keydown', { key: 'Enter' });
    expect(inputClick).toHaveBeenCalled();
    inputClick.mockRestore();

    const file = new File(['synthetic teacher photo'], 'teacher.png', { type: 'image/png' });
    await photoDropzone.trigger('drop', { dataTransfer: { files: [file] } });
    expect(photoDropzone.get('img').attributes('alt')).toBe('Teacher photo preview');
    expect(photoDropzone.get('img').attributes('src')).toMatch(/^blob:/);
    expect(photoDropzone.text()).toContain('Selected: teacher.png');

    wrapper.unmount();
  });
});
