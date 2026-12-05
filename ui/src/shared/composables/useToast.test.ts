import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { clearToasts, pauseToast, resumeToast, showToast, useToast } from './useToast';

describe('useToast', () => {
  beforeEach(() => {
    vi.useFakeTimers();
    clearToasts();
  });

  afterEach(() => {
    clearToasts();
    vi.useRealTimers();
  });

  it('automatically removes transient feedback after the configured duration', () => {
    const toast = useToast();
    showToast({ message: 'Academic term updated.', tone: 'success' });

    expect(toast.toasts.value).toHaveLength(1);
    vi.advanceTimersByTime(4_999);
    expect(toast.toasts.value).toHaveLength(1);
    vi.advanceTimersByTime(1);
    expect(toast.toasts.value).toHaveLength(0);
  });

  it('limits the viewport to the three newest messages', () => {
    const toast = useToast();
    showToast({ message: 'First' });
    showToast({ message: 'Second' });
    showToast({ message: 'Third' });
    showToast({ message: 'Fourth' });

    expect(toast.toasts.value.map((item) => item.message)).toEqual(['Second', 'Third', 'Fourth']);
  });

  it('pauses until both hover and focus interactions have ended', () => {
    const toast = useToast();
    const id = showToast({ message: 'Saved' });

    vi.advanceTimersByTime(2_000);
    pauseToast(id);
    pauseToast(id);
    vi.advanceTimersByTime(10_000);
    expect(toast.toasts.value).toHaveLength(1);

    resumeToast(id);
    vi.advanceTimersByTime(10_000);
    expect(toast.toasts.value).toHaveLength(1);

    resumeToast(id);
    vi.advanceTimersByTime(2_999);
    expect(toast.toasts.value).toHaveLength(1);
    vi.advanceTimersByTime(1);
    expect(toast.toasts.value).toHaveLength(0);
  });

  it('rejects empty messages', () => {
    expect(() => showToast({ message: '   ' })).toThrow('Toast messages cannot be empty.');
  });
});
