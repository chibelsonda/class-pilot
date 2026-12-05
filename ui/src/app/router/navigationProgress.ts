import { readonly, ref } from 'vue';

const minimumVisibleDuration = 180;
const completionDuration = 140;

const visible = ref(false);
const completing = ref(false);

let navigationSequence = 0;
let startedAt = 0;
let completionTimer: ReturnType<typeof setTimeout> | null = null;
let hideTimer: ReturnType<typeof setTimeout> | null = null;

function clearTimers(): void {
  if (completionTimer) clearTimeout(completionTimer);
  if (hideTimer) clearTimeout(hideTimer);
  completionTimer = null;
  hideTimer = null;
}

export function startNavigationProgress(): void {
  navigationSequence += 1;
  clearTimers();
  startedAt = Date.now();
  completing.value = false;
  visible.value = true;
}

export function completeNavigationProgress(): void {
  if (!visible.value) return;

  const sequence = navigationSequence;
  const elapsed = Date.now() - startedAt;
  const remaining = Math.max(minimumVisibleDuration - elapsed, 0);

  completionTimer = setTimeout(() => {
    if (sequence !== navigationSequence) return;
    completing.value = true;
    hideTimer = setTimeout(() => {
      if (sequence !== navigationSequence) return;
      visible.value = false;
      completing.value = false;
      hideTimer = null;
    }, completionDuration);
    completionTimer = null;
  }, remaining);
}

export function resetNavigationProgress(): void {
  navigationSequence += 1;
  clearTimers();
  visible.value = false;
  completing.value = false;
}

export const navigationProgress = {
  visible: readonly(visible),
  completing: readonly(completing),
};
