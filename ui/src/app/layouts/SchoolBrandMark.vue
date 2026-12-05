<script setup lang="ts">
import { computed, ref, watch } from 'vue';
import { GraduationCap } from 'lucide-vue-next';

const props = defineProps<{
  logoUrl: string | null;
  schoolName: string;
}>();

const imageFailed = ref(false);
const showLogo = computed(() => Boolean(props.logoUrl && !imageFailed.value));

watch(
  () => props.logoUrl,
  () => {
    imageFailed.value = false;
  },
);
</script>

<template>
  <span
    class="grid size-10 shrink-0 place-items-center overflow-hidden rounded-xl border border-slate-200 bg-white shadow-sm dark:border-slate-700 dark:bg-slate-900"
  >
    <img
      v-if="showLogo"
      data-test="school-sidebar-logo"
      :src="logoUrl ?? undefined"
      alt=""
      class="size-full object-contain p-1"
      @error="imageFailed = true"
    />
    <span
      v-else
      data-test="school-sidebar-logo-fallback"
      class="grid size-full place-items-center bg-brand-600 text-white"
      aria-hidden="true"
    >
      <GraduationCap :size="21" />
    </span>
  </span>
  <span class="sr-only">{{ schoolName }} branding</span>
</template>
