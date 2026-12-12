<script setup lang="ts">
import {
  Dialog,
  DialogDescription,
  DialogPanel,
  DialogTitle,
  TransitionChild,
  TransitionRoot,
} from '@headlessui/vue';
import { X } from 'lucide-vue-next';
import { onUnmounted, watch } from 'vue';
import { registerFormDrawer, unregisterFormDrawer } from '@/shared/composables/formDrawerState';

const props = withDefaults(
  defineProps<{
    open: boolean;
    title: string;
    description?: string | null | undefined;
    closeDisabled?: boolean;
  }>(),
  { description: null, closeDisabled: false },
);

const emit = defineEmits<{ close: [] }>();
const drawerInstance = Symbol('form-drawer');

function registerOpenDrawer(): void {
  registerFormDrawer(drawerInstance);
}

function unregisterOpenDrawer(): void {
  unregisterFormDrawer(drawerInstance);
}

watch(
  () => props.open,
  (open) => {
    if (open) registerOpenDrawer();
  },
  { immediate: true },
);

onUnmounted(unregisterOpenDrawer);

function requestClose(): void {
  emit('close');
}
</script>

<template>
  <TransitionRoot appear :show="open" as="template" @after-leave="unregisterOpenDrawer">
    <Dialog as="div" class="relative z-50" @close="closeDisabled ? undefined : requestClose()">
      <TransitionChild
        as="template"
        enter="ease-out duration-200"
        enter-from="opacity-0"
        enter-to="opacity-100"
        leave="ease-in duration-150"
        leave-from="opacity-100"
        leave-to="opacity-0"
      >
        <div class="fixed inset-0 bg-slate-950/40 backdrop-blur-[1px]" aria-hidden="true" />
      </TransitionChild>

      <div class="fixed inset-0 overflow-hidden">
        <div class="absolute inset-0 overflow-hidden">
          <div class="pointer-events-none fixed inset-y-0 right-0 flex max-w-full pl-6 sm:pl-12">
            <TransitionChild
              as="template"
              enter="transform transition ease-out duration-250"
              enter-from="translate-x-full"
              enter-to="translate-x-0"
              leave="transform transition ease-in duration-200"
              leave-from="translate-x-0"
              leave-to="translate-x-full"
            >
              <DialogPanel
                data-form-drawer
                class="pointer-events-auto flex h-full w-screen max-w-xl flex-col bg-white shadow-2xl dark:bg-slate-950"
              >
                <div
                  class="flex items-start justify-between gap-6 border-b border-slate-200 px-5 py-5 dark:border-slate-800 sm:px-6"
                >
                  <div>
                    <DialogTitle class="text-xl font-semibold text-slate-950 dark:text-white">
                      {{ title }}
                    </DialogTitle>
                    <DialogDescription
                      v-if="description"
                      class="mt-1 text-sm leading-6 text-slate-500"
                    >
                      {{ description }}
                    </DialogDescription>
                  </div>
                  <button
                    type="button"
                    class="rounded-lg p-2 text-slate-500 hover:bg-slate-100 focus:outline-none focus-visible:ring-2 focus-visible:ring-brand-600 dark:hover:bg-slate-800"
                    :disabled="closeDisabled"
                    aria-label="Close panel"
                    @click="requestClose"
                  >
                    <X :size="20" />
                  </button>
                </div>

                <div class="min-h-0 flex-1 overflow-y-auto px-5 py-6 sm:px-6">
                  <slot />
                </div>

                <div
                  v-if="$slots.footer"
                  class="border-t border-slate-200 bg-slate-50 px-5 py-4 dark:border-slate-800 dark:bg-slate-900 sm:px-6"
                >
                  <slot name="footer" />
                </div>
              </DialogPanel>
            </TransitionChild>
          </div>
        </div>
      </div>
    </Dialog>
  </TransitionRoot>
</template>
