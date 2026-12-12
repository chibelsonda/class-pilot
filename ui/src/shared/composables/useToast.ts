import { readonly, ref } from 'vue';

export type ToastTone = 'success' | 'info' | 'warning' | 'danger';

export interface ToastItem {
  id: string;
  message: string;
  tone: ToastTone;
  title?: string | undefined;
  durationMs: number;
}

interface ToastInput {
  message: string;
  tone?: ToastTone;
  title?: string | undefined;
  durationMs?: number;
}

interface ToastTimer {
  handle: ReturnType<typeof setTimeout>;
  remainingMs: number;
  startedAt: number;
}

const DEFAULT_DURATION_MS = 5_000;
const MAX_VISIBLE_TOASTS = 3;
const toastItems = ref<ToastItem[]>([]);
const toastTimers = new Map<string, ToastTimer>();
const toastPauseCounts = new Map<string, number>();
let toastSequence = 0;

function clearTimer(id: string): void {
  const timer = toastTimers.get(id);
  if (!timer) return;
  clearTimeout(timer.handle);
  toastTimers.delete(id);
}

function scheduleRemoval(id: string, durationMs: number): void {
  if (durationMs <= 0) return;
  clearTimer(id);
  toastTimers.set(id, {
    handle: setTimeout(() => removeToast(id), durationMs),
    remainingMs: durationMs,
    startedAt: Date.now(),
  });
}

export function removeToast(id: string): void {
  clearTimer(id);
  toastPauseCounts.delete(id);
  toastItems.value = toastItems.value.filter((toast) => toast.id !== id);
}

export function showToast(input: ToastInput): string {
  const message = input.message.trim();
  if (!message) throw new Error('Toast messages cannot be empty.');

  const tone = input.tone ?? 'info';
  const duplicate = toastItems.value.find(
    (toast) => toast.message === message && toast.tone === tone,
  );
  if (duplicate) removeToast(duplicate.id);

  while (toastItems.value.length >= MAX_VISIBLE_TOASTS) {
    const oldestToast = toastItems.value[0];
    if (!oldestToast) break;
    removeToast(oldestToast.id);
  }

  const toast: ToastItem = {
    id: `app-toast-${++toastSequence}`,
    message,
    tone,
    durationMs: input.durationMs ?? DEFAULT_DURATION_MS,
    ...(input.title ? { title: input.title } : {}),
  };
  toastItems.value = [...toastItems.value, toast];
  scheduleRemoval(toast.id, toast.durationMs);
  return toast.id;
}

export function pauseToast(id: string): void {
  const pauseCount = toastPauseCounts.get(id) ?? 0;
  toastPauseCounts.set(id, pauseCount + 1);
  if (pauseCount > 0) return;

  const timer = toastTimers.get(id);
  if (!timer) return;
  clearTimeout(timer.handle);
  toastTimers.set(id, {
    ...timer,
    remainingMs: Math.max(0, timer.remainingMs - (Date.now() - timer.startedAt)),
  });
}

export function resumeToast(id: string): void {
  const pauseCount = toastPauseCounts.get(id) ?? 0;
  if (pauseCount === 0) return;
  if (pauseCount > 1) {
    toastPauseCounts.set(id, pauseCount - 1);
    return;
  }
  toastPauseCounts.delete(id);

  const timer = toastTimers.get(id);
  if (!timer) return;
  scheduleRemoval(id, timer.remainingMs);
}

export function clearToasts(): void {
  for (const toast of toastItems.value) clearTimer(toast.id);
  toastPauseCounts.clear();
  toastItems.value = [];
}

export function useToast() {
  return {
    toasts: readonly(toastItems),
    show: showToast,
    success: (message: string, title?: string) => showToast({ message, tone: 'success', title }),
    info: (message: string, title?: string) => showToast({ message, tone: 'info', title }),
    warning: (message: string, title?: string) =>
      showToast({ message, tone: 'warning', title, durationMs: 8_000 }),
    danger: (message: string, title?: string) =>
      showToast({ message, tone: 'danger', title, durationMs: 8_000 }),
    remove: removeToast,
    pause: pauseToast,
    resume: resumeToast,
    clear: clearToasts,
  };
}
