import { flushPromises, mount, type VueWrapper } from '@vue/test-utils';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import ConfirmationDialog from './ConfirmationDialog.vue';

class ResizeObserverStub {
  observe(): void {}
  unobserve(): void {}
  disconnect(): void {}
}

let wrapper: VueWrapper | null = null;

beforeAll(() => {
  vi.stubGlobal('ResizeObserver', ResizeObserverStub);
});

afterAll(() => {
  vi.unstubAllGlobals();
});

afterEach(async () => {
  const confirmation = useConfirmationDialog();
  while (confirmation.activeConfirmation.value) {
    confirmation.cancel();
    await flushPromises();
  }
  wrapper?.unmount();
  wrapper = null;
});

function mountDialog(): VueWrapper {
  wrapper = mount(ConfirmationDialog, { attachTo: document.body });
  return wrapper;
}

function getDialog(): HTMLElement {
  const dialog = document.body.querySelector<HTMLElement>('[role="dialog"]');
  if (!dialog) throw new Error('Confirmation dialog was not found.');
  return dialog;
}

function clickButton(label: string): void {
  const button = [...document.body.querySelectorAll<HTMLButtonElement>('button')].find(
    (candidate) => candidate.textContent?.trim() === label,
  );
  if (!button) throw new Error(`${label} button was not found.`);
  button.click();
}

describe('ConfirmationDialog', () => {
  it('resolves true after an accessible destructive confirmation', async () => {
    mountDialog();
    const { requestConfirmation } = useConfirmationDialog();
    const result = requestConfirmation({
      title: 'Archive academic term?',
      message: 'Historical schedules will be preserved.',
      confirmLabel: 'Archive',
      tone: 'danger',
    });
    await flushPromises();

    const panel = getDialog();
    expect(panel.getAttribute('aria-labelledby')).toBeTruthy();
    expect(panel.getAttribute('aria-describedby')).toBeTruthy();
    expect(panel.textContent).toContain('Archive academic term?');
    expect(panel.textContent).toContain('Historical schedules will be preserved.');

    clickButton('Archive');
    await expect(result).resolves.toBe(true);
  });

  it('resolves false when the safe cancel action is selected', async () => {
    mountDialog();
    const { requestConfirmation } = useConfirmationDialog();
    const result = requestConfirmation({
      title: 'Publish approved schedule?',
      message: 'Published entries become immutable.',
      confirmLabel: 'Publish',
    });
    await flushPromises();

    clickButton('Cancel');

    await expect(result).resolves.toBe(false);
  });

  it('treats Escape as cancellation', async () => {
    mountDialog();
    const { requestConfirmation } = useConfirmationDialog();
    const result = requestConfirmation({
      title: 'Archive record?',
      message: 'Historical references will be preserved.',
      tone: 'danger',
    });
    await flushPromises();

    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));

    await expect(result).resolves.toBe(false);
  });

  it('presents queued confirmations one at a time', async () => {
    mountDialog();
    const { requestConfirmation } = useConfirmationDialog();
    const firstResult = requestConfirmation({ title: 'First action?', message: 'First message.' });
    const secondResult = requestConfirmation({
      title: 'Second action?',
      message: 'Second message.',
    });
    await flushPromises();

    expect(getDialog().textContent).toContain('First action?');
    clickButton('Confirm');
    await expect(firstResult).resolves.toBe(true);
    await flushPromises();

    expect(getDialog().textContent).toContain('Second action?');
    clickButton('Cancel');
    await expect(secondResult).resolves.toBe(false);
  });
});
