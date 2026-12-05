<script setup lang="ts">
import {
  Dialog,
  DialogDescription,
  DialogPanel,
  DialogTitle,
  TransitionChild,
  TransitionRoot,
} from '@headlessui/vue';
import { CircleHelp, TriangleAlert } from 'lucide-vue-next';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';

const { activeConfirmation, confirm, cancel } = useConfirmationDialog();
</script>

<template>
  <TransitionRoot appear :show="Boolean(activeConfirmation)" as="template">
    <Dialog as="div" class="relative z-[70]" @close="cancel">
      <TransitionChild
        as="template"
        enter="ease-out duration-200"
        enter-from="opacity-0"
        enter-to="opacity-100"
        leave="ease-in duration-150"
        leave-from="opacity-100"
        leave-to="opacity-0"
      >
        <div class="fixed inset-0 bg-slate-950/55 backdrop-blur-[1px]" aria-hidden="true" />
      </TransitionChild>

      <div class="fixed inset-0 overflow-y-auto p-4 sm:p-6">
        <div class="flex min-h-full items-center justify-center">
          <TransitionChild
            as="template"
            enter="ease-out duration-200"
            enter-from="translate-y-2 scale-95 opacity-0"
            enter-to="translate-y-0 scale-100 opacity-100"
            leave="ease-in duration-150"
            leave-from="translate-y-0 scale-100 opacity-100"
            leave-to="translate-y-2 scale-95 opacity-0"
          >
            <DialogPanel
              data-confirmation-dialog
              class="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl dark:border-white/10 dark:bg-[#181818]"
            >
              <template v-if="activeConfirmation">
                <div class="flex items-start gap-4">
                  <div
                    class="grid size-11 shrink-0 place-items-center rounded-full"
                    :class="
                      activeConfirmation.options.tone === 'danger'
                        ? 'bg-red-50 text-red-600 dark:bg-red-950/60 dark:text-red-300'
                        : 'bg-brand-50 text-brand-700 dark:bg-brand-950/60 dark:text-brand-300'
                    "
                    aria-hidden="true"
                  >
                    <TriangleAlert v-if="activeConfirmation.options.tone === 'danger'" :size="22" />
                    <CircleHelp v-else :size="22" />
                  </div>
                  <div class="min-w-0 flex-1">
                    <DialogTitle class="text-lg font-semibold text-slate-950 dark:text-white">
                      {{ activeConfirmation.options.title }}
                    </DialogTitle>
                    <DialogDescription
                      class="mt-2 text-sm leading-6 text-slate-600 dark:text-slate-300"
                    >
                      {{ activeConfirmation.options.message }}
                    </DialogDescription>
                  </div>
                </div>

                <div class="mt-6 flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
                  <BaseButton variant="secondary" @click="cancel">
                    {{ activeConfirmation.options.cancelLabel }}
                  </BaseButton>
                  <BaseButton
                    :variant="activeConfirmation.options.tone === 'danger' ? 'danger' : 'primary'"
                    @click="confirm"
                  >
                    {{ activeConfirmation.options.confirmLabel }}
                  </BaseButton>
                </div>
              </template>
            </DialogPanel>
          </TransitionChild>
        </div>
      </div>
    </Dialog>
  </TransitionRoot>
</template>
