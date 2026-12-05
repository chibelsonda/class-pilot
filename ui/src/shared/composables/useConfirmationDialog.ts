import { readonly, shallowRef } from 'vue';

export type ConfirmationTone = 'primary' | 'danger';

export interface ConfirmationOptions {
  title: string;
  message: string;
  confirmLabel?: string;
  cancelLabel?: string;
  tone?: ConfirmationTone;
}

interface PendingConfirmation {
  options: Required<ConfirmationOptions>;
  resolve: (confirmed: boolean) => void;
}

const activeConfirmation = shallowRef<PendingConfirmation | null>(null);
const confirmationQueue: PendingConfirmation[] = [];

function presentNextConfirmation(): void {
  if (!activeConfirmation.value) {
    activeConfirmation.value = confirmationQueue.shift() ?? null;
  }
}

function requestConfirmation(options: ConfirmationOptions): Promise<boolean> {
  return new Promise((resolve) => {
    confirmationQueue.push({
      options: {
        confirmLabel: 'Confirm',
        cancelLabel: 'Cancel',
        tone: 'primary',
        ...options,
      },
      resolve,
    });
    presentNextConfirmation();
  });
}

function settleConfirmation(confirmed: boolean): void {
  const pending = activeConfirmation.value;
  if (!pending) return;

  activeConfirmation.value = null;
  pending.resolve(confirmed);
  queueMicrotask(presentNextConfirmation);
}

export function useConfirmationDialog() {
  return {
    activeConfirmation: readonly(activeConfirmation),
    requestConfirmation,
    confirm: () => settleConfirmation(true),
    cancel: () => settleConfirmation(false),
  };
}
