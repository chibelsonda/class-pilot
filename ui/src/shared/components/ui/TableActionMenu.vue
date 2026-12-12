<script setup lang="ts">
import { nextTick, onBeforeUnmount, onMounted, provide, ref, useId } from 'vue';
import { EllipsisVertical } from 'lucide-vue-next';
import { tableActionMenuContextKey } from './tableActionMenuContext';

const props = withDefaults(
  defineProps<{
    label?: string;
    compact?: boolean;
  }>(),
  {
    label: 'Open row actions',
    compact: false,
  },
);

const anchor = ref<HTMLElement | null>(null);
const button = ref<HTMLButtonElement | null>(null);
const menu = ref<HTMLElement | null>(null);
const isOpen = ref(false);
const menuStyle = ref<Record<string, string>>({
  left: '0px',
  top: '0px',
});
const componentId = useId();
const buttonId = `table-action-button-${componentId}`;
const menuId = `table-action-menu-${componentId}`;

const MENU_WIDTH = 224;
const MENU_ESTIMATED_HEIGHT = 240;
const VIEWPORT_MARGIN = 8;
const MENU_GAP = 6;

function updatePosition(): void {
  const rect = anchor.value?.getBoundingClientRect();
  if (!rect) return;

  const maxLeft = Math.max(VIEWPORT_MARGIN, window.innerWidth - MENU_WIDTH - VIEWPORT_MARGIN);
  const left = Math.min(Math.max(VIEWPORT_MARGIN, rect.right - MENU_WIDTH), maxLeft);
  const openAbove =
    rect.bottom + MENU_ESTIMATED_HEIGHT > window.innerHeight &&
    rect.top > window.innerHeight - rect.bottom;

  menuStyle.value = openAbove
    ? {
        bottom: `${window.innerHeight - rect.top + MENU_GAP}px`,
        left: `${left}px`,
      }
    : {
        left: `${left}px`,
        top: `${rect.bottom + MENU_GAP}px`,
      };
}

function menuItems(): HTMLElement[] {
  return Array.from(
    menu.value?.querySelectorAll<HTMLElement>('[role="menuitem"]:not([aria-disabled="true"])') ??
      [],
  );
}

async function focusMenuItem(position: 'first' | 'last'): Promise<void> {
  await nextTick();
  const items = menuItems();
  const item = position === 'first' ? items[0] : items.at(-1);
  item?.focus({ preventScroll: true });
}

function openMenu(focus: 'none' | 'first' | 'last' = 'none'): void {
  updatePosition();
  isOpen.value = true;
  if (focus !== 'none') void focusMenuItem(focus);
}

function closeMenu(restoreFocus = false): void {
  isOpen.value = false;
  if (restoreFocus) {
    void nextTick(() => button.value?.focus({ preventScroll: true }));
  }
}

function toggleMenu(event: MouseEvent): void {
  if (isOpen.value) {
    closeMenu();
    return;
  }

  openMenu(event.detail === 0 ? 'first' : 'none');
}

function handleButtonKeydown(event: KeyboardEvent): void {
  if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
    event.preventDefault();
    openMenu(event.key === 'ArrowDown' ? 'first' : 'last');
  }
}

function handleMenuKeydown(event: KeyboardEvent): void {
  const items = menuItems();
  const currentIndex = items.indexOf(document.activeElement as HTMLElement);

  if (event.key === 'Escape') {
    event.preventDefault();
    event.stopPropagation();
    closeMenu(true);
    return;
  }

  if (event.key === 'Tab') {
    closeMenu();
    return;
  }

  let nextIndex: number | null = null;
  if (event.key === 'ArrowDown') nextIndex = currentIndex < items.length - 1 ? currentIndex + 1 : 0;
  if (event.key === 'ArrowUp') nextIndex = currentIndex > 0 ? currentIndex - 1 : items.length - 1;
  if (event.key === 'Home') nextIndex = 0;
  if (event.key === 'End') nextIndex = items.length - 1;

  const nextItem = nextIndex === null ? undefined : items[nextIndex];
  if (!nextItem) return;
  event.preventDefault();
  nextItem.focus({ preventScroll: true });
}

function handleDocumentPointerDown(event: PointerEvent): void {
  const target = event.target;
  if (!(target instanceof Node)) return;
  if (anchor.value?.contains(target) || menu.value?.contains(target)) return;
  closeMenu();
}

provide(tableActionMenuContextKey, { close: () => closeMenu() });

onMounted(() => {
  window.addEventListener('resize', updatePosition);
  window.addEventListener('scroll', updatePosition, true);
  document.addEventListener('pointerdown', handleDocumentPointerDown);
});

onBeforeUnmount(() => {
  window.removeEventListener('resize', updatePosition);
  window.removeEventListener('scroll', updatePosition, true);
  document.removeEventListener('pointerdown', handleDocumentPointerDown);
});
</script>

<template>
  <div class="inline-block text-left">
    <span ref="anchor" class="inline-flex">
      <button
        :id="buttonId"
        ref="button"
        type="button"
        class="grid text-slate-600 hover:text-slate-950 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600 dark:text-slate-300 dark:hover:text-white"
        :class="
          props.compact
            ? 'size-6 items-start justify-items-end rounded-none bg-transparent p-0 hover:bg-transparent dark:bg-transparent dark:hover:bg-transparent'
            : 'size-9 place-items-center rounded-lg hover:bg-slate-100 dark:hover:bg-slate-800'
        "
        :aria-label="label"
        :title="label"
        aria-haspopup="menu"
        :aria-controls="isOpen ? menuId : undefined"
        :aria-expanded="isOpen"
        @click="toggleMenu"
        @keydown="handleButtonKeydown"
      >
        <EllipsisVertical
          :size="props.compact ? 14 : 18"
          :stroke-width="props.compact ? 1.5 : 2"
          aria-hidden="true"
        />
      </button>
    </span>

    <Teleport to="body">
      <Transition
        enter="transition duration-100 motion-reduce:transition-none"
        enter-from="scale-95 opacity-0"
        enter-to="scale-100 opacity-100"
        leave="transition duration-75 motion-reduce:transition-none"
        leave-from="scale-100 opacity-100"
        leave-to="scale-95 opacity-0"
      >
        <div
          v-if="isOpen"
          :id="menuId"
          ref="menu"
          :style="menuStyle"
          role="menu"
          :aria-labelledby="buttonId"
          class="table-action-menu fixed z-[80] max-h-80 w-56 overflow-y-auto rounded-xl border border-slate-200 bg-white p-1.5 shadow-xl focus:outline-none dark:border-slate-700 dark:bg-slate-900"
          @keydown="handleMenuKeydown"
        >
          <slot />
        </div>
      </Transition>
    </Teleport>
  </div>
</template>

<style scoped>
.table-action-menu {
  scrollbar-width: none;
}

.table-action-menu::-webkit-scrollbar {
  display: none;
}
</style>
