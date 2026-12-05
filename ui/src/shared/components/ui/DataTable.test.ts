import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import DataTable from './DataTable.vue';

describe('DataTable', () => {
  it('renders accessible columns, rows, and pagination', async () => {
    const wrapper = mount(DataTable, {
      props: {
        caption: 'Teachers',
        columns: [
          { key: 'name', label: 'Name' },
          { key: 'actions', label: 'Actions', headerClass: 'text-right' },
        ],
        totalLabel: '12 teachers',
        page: 2,
        totalPages: 3,
      },
      slots: {
        default: '<tr><td>Lena</td><td>Menu</td></tr>',
      },
    });

    expect(wrapper.get('caption').text()).toBe('Teachers');
    expect(wrapper.findAll('th').map((header) => header.text())).toEqual(['Name', 'Actions']);
    expect(wrapper.text()).toContain('12 teachers');
    expect(wrapper.text()).toContain('Page 2 of 3');

    await wrapper.get('button:first-of-type').trigger('click');
    await wrapper.get('button:last-of-type').trigger('click');

    expect(wrapper.emitted('previous')).toHaveLength(1);
    expect(wrapper.emitted('next')).toHaveLength(1);
  });

  it('disables pagination at its bounds', () => {
    const wrapper = mount(DataTable, {
      props: {
        caption: 'Teachers',
        columns: [{ key: 'name', label: 'Name' }],
        totalLabel: '1 teacher',
        page: 1,
        totalPages: 1,
      },
    });

    expect(
      wrapper.findAll('button').every((button) => button.attributes('disabled') !== undefined),
    ).toBe(true);
  });
});
