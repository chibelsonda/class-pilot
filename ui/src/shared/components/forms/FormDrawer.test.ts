import { mount, type VueWrapper } from '@vue/test-utils';
import { nextTick } from 'vue';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import FormDrawer from './FormDrawer.vue';

const mountedDrawers: VueWrapper[] = [];

class ResizeObserverStub {
  observe(): void {}
  unobserve(): void {}
  disconnect(): void {}
}

beforeAll(() => {
  vi.stubGlobal('ResizeObserver', ResizeObserverStub);
});

afterAll(() => {
  vi.unstubAllGlobals();
});

function mountDrawer(open: boolean, description?: string): VueWrapper {
  const wrapper = mount(FormDrawer, {
    attachTo: document.body,
    props: {
      open,
      title: 'Edit record',
      description,
    },
    slots: {
      default: '<div role="alert">Drawer validation error</div>',
    },
  });

  mountedDrawers.push(wrapper);
  return wrapper;
}

afterEach(() => {
  for (const drawer of mountedDrawers.splice(0)) drawer.unmount();
  document.documentElement.removeAttribute('data-form-drawer-open');
});

describe('FormDrawer', () => {
  it('marks the document while open and identifies drawer-owned feedback', async () => {
    const wrapper = mountDrawer(true);
    await nextTick();

    expect(document.documentElement.hasAttribute('data-form-drawer-open')).toBe(true);
    expect(document.body.querySelector('[data-form-drawer]')).not.toBeNull();
    expect(document.body.querySelector('[data-form-drawer] [role="alert"]')?.textContent).toBe(
      'Drawer validation error',
    );
    expect(wrapper.exists()).toBe(true);
  });

  it('programmatically associates its title and description with the dialog', async () => {
    mountDrawer(true, 'Update the selected school record.');
    await nextTick();

    const dialog = document.body.querySelector('[role="dialog"]');
    const labelledBy = dialog?.getAttribute('aria-labelledby');
    const describedBy = dialog?.getAttribute('aria-describedby');

    expect(labelledBy).toBeTruthy();
    expect(describedBy).toBeTruthy();
    expect(document.getElementById(labelledBy ?? '')?.textContent).toContain('Edit record');
    expect(document.getElementById(describedBy ?? '')?.textContent).toContain(
      'Update the selected school record.',
    );
  });

  it('keeps the global state until every open drawer is unmounted', () => {
    const firstDrawer = mountDrawer(true);
    const secondDrawer = mountDrawer(true);

    firstDrawer.unmount();
    expect(document.documentElement.hasAttribute('data-form-drawer-open')).toBe(true);

    secondDrawer.unmount();
    expect(document.documentElement.hasAttribute('data-form-drawer-open')).toBe(false);
  });
});
