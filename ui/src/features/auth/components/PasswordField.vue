<script setup lang="ts">
import { ref, useId } from 'vue';
import { Field } from 'vee-validate';
import { Eye, EyeOff } from 'lucide-vue-next';

const props = withDefaults(
  defineProps<{
    id?: string | null;
    name: string;
    autocomplete?: 'current-password' | 'new-password';
    invalid?: boolean;
    describedBy?: string | null | undefined;
    label?: string;
  }>(),
  {
    id: null,
    describedBy: null,
    autocomplete: 'current-password',
    invalid: false,
    label: 'password',
  },
);

const inputId = props.id ?? useId();
const visible = ref(false);
</script>

<template>
  <Field v-slot="{ field }" :name="props.name">
    <div class="relative mt-1.5">
      <input
        :id="inputId"
        v-bind="field"
        :type="visible ? 'text' : 'password'"
        :autocomplete="props.autocomplete"
        class="form-input !mt-0 pr-12"
        :aria-invalid="props.invalid"
        :aria-describedby="props.describedBy ?? undefined"
      />
      <button
        type="button"
        class="absolute inset-y-px right-px grid w-11 place-items-center rounded-r-lg text-slate-600 transition hover:bg-slate-100 hover:text-slate-950 focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-[-3px] focus-visible:outline-brand-600 dark:text-slate-300 dark:hover:bg-slate-800 dark:hover:text-white"
        :aria-label="`${visible ? 'Hide' : 'Show'} ${props.label}`"
        :aria-pressed="visible"
        :aria-controls="inputId"
        @click="visible = !visible"
      >
        <EyeOff v-if="visible" :size="19" aria-hidden="true" />
        <Eye v-else :size="19" aria-hidden="true" />
      </button>
    </div>
  </Field>
</template>
