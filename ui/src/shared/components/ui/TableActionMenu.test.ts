import { flushPromises, mount } from '@vue/test-utils';
import { createMemoryHistory, createRouter } from 'vue-router';
import { h } from 'vue';
import { Pencil } from 'lucide-vue-next';
import { afterEach, describe, expect, it, vi } from 'vitest';
import TableActionMenu from './TableActionMenu.vue';
import TableActionMenuItem from './TableActionMenuItem.vue';

afterEach(() => {
  document.body.innerHTML = '';
});

describe('TableActionMenu', () => {
  it('opens an accessible labeled menu and invokes its action', async () => {
    const onEdit = vi.fn();
    const wrapper = mount(TableActionMenu, {
      attachTo: document.body,
      props: { label: 'Actions for English' },
      slots: {
        default: () => h(TableActionMenuItem, { label: 'Edit', icon: Pencil, onSelect: onEdit }),
      },
    });

    const trigger = wrapper.get('button[aria-label="Actions for English"]');
    const triggerElement = trigger.element;
    if (!(triggerElement instanceof HTMLButtonElement)) throw new Error('Expected menu button.');
    triggerElement.focus();
    await trigger.trigger('click', { detail: 1 });
    await flushPromises();

    const item = document.body.querySelector<HTMLButtonElement>('[role="menuitem"]');
    const menu = document.body.querySelector<HTMLElement>('[role="menu"]');
    expect(menu?.classList.contains('table-action-menu')).toBe(true);
    expect(trigger.attributes('aria-expanded')).toBe('true');
    expect(document.activeElement).toBe(triggerElement);
    expect(item?.textContent).toContain('Edit');
    expect(item?.querySelector('svg')).not.toBeNull();
    item?.click();
    expect(onEdit).toHaveBeenCalledOnce();

    wrapper.unmount();
  });

  it('supports keyboard opening, navigation, and escape focus restoration', async () => {
    const wrapper = mount(TableActionMenu, {
      attachTo: document.body,
      slots: {
        default: () => [
          h(TableActionMenuItem, { label: 'Edit', icon: Pencil }),
          h(TableActionMenuItem, { label: 'Archive', icon: Pencil }),
        ],
      },
    });

    const trigger = wrapper.get('button[aria-label="Open row actions"]');
    const triggerElement = trigger.element;
    if (!(triggerElement instanceof HTMLButtonElement)) throw new Error('Expected menu button.');
    triggerElement.focus();
    await trigger.trigger('keydown', { key: 'ArrowDown' });
    await flushPromises();

    const items = Array.from(document.body.querySelectorAll<HTMLElement>('[role="menuitem"]'));
    expect(document.activeElement).toBe(items[0]);

    items[0]?.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true }));
    await flushPromises();
    expect(document.activeElement).toBe(items[1]);

    items[1]?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    await flushPromises();
    expect(document.body.querySelector('[role="menu"]')).toBeNull();
    expect(document.activeElement).toBe(triggerElement);

    wrapper.unmount();
  });

  it('supports router links inside the menu', async () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [{ path: '/edit', name: 'edit', component: { template: '<div />' } }],
    });
    const wrapper = mount(TableActionMenu, {
      attachTo: document.body,
      global: { plugins: [router] },
      slots: {
        default: () =>
          h(TableActionMenuItem, { label: 'Edit', icon: Pencil, to: { name: 'edit' } }),
      },
    });

    await wrapper.get('button[aria-label="Open row actions"]').trigger('click');
    await flushPromises();
    const link = document.body.querySelector<HTMLAnchorElement>('[role="menuitem"]');
    expect(link?.getAttribute('href')).toBe('/edit');

    wrapper.unmount();
  });

  it('supports a compact trigger for dense schedule cards', () => {
    const wrapper = mount(TableActionMenu, {
      props: { compact: true },
    });

    expect(wrapper.get('button').classes()).toContain('size-6');
    expect(wrapper.get('button').classes()).toContain('bg-transparent');
    expect(wrapper.get('button').classes()).toContain('items-start');
    expect(wrapper.get('button').classes()).toContain('justify-items-end');
    expect(wrapper.get('button').classes()).toContain('rounded-none');
    expect(wrapper.get('svg').attributes('width')).toBe('14');
    wrapper.unmount();
  });
});
