<script setup lang="ts">
import { computed, ref, watch } from 'vue';

const props = withDefaults(
  defineProps<{
    name: string;
    src?: string | null;
    size?: 'xs' | 'sm' | 'md' | 'lg';
  }>(),
  {
    src: null,
    size: 'md',
  },
);

const imageFailed = ref(false);
const imageSource = computed(() =>
  props.src && !imageFailed.value ? props.src : '/default-teacher-avatar.svg',
);
const sizeClass = computed(
  () =>
    ({
      xs: 'size-6',
      sm: 'size-9',
      md: 'size-11',
      lg: 'size-20',
    })[props.size],
);

watch(
  () => props.src,
  () => {
    imageFailed.value = false;
  },
);
</script>

<template>
  <img
    :src="imageSource"
    alt=""
    :class="[
      sizeClass,
      'shrink-0 rounded-full border border-slate-200 bg-slate-100 object-cover dark:border-slate-700 dark:bg-slate-800',
    ]"
    :title="`${name} profile photo`"
    @error="imageFailed = true"
  />
</template>
