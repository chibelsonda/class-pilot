import { computed, ref } from 'vue';

const openDrawerInstances = new Set<symbol>();
const openDrawerCount = ref(0);

export const isFormDrawerOpen = computed(() => openDrawerCount.value > 0);

function syncDrawerState(): void {
  openDrawerCount.value = openDrawerInstances.size;

  if (typeof document === 'undefined') return;
  document.documentElement.toggleAttribute('data-form-drawer-open', openDrawerCount.value > 0);
}

export function registerFormDrawer(instance: symbol): void {
  openDrawerInstances.add(instance);
  syncDrawerState();
}

export function unregisterFormDrawer(instance: symbol): void {
  openDrawerInstances.delete(instance);
  syncDrawerState();
}
