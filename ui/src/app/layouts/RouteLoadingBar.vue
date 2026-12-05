<script setup lang="ts">
import { navigationProgress } from '@/app/router/navigationProgress';
</script>

<template>
  <div
    v-if="navigationProgress.visible.value"
    class="absolute inset-x-0 top-full z-40 h-0.5 overflow-hidden bg-brand-100 dark:bg-brand-950"
    role="progressbar"
    aria-label="Loading page"
  >
    <span
      class="route-loading-indicator absolute inset-y-0 bg-brand-600 dark:bg-brand-400"
      :class="navigationProgress.completing.value ? 'is-completing' : 'is-loading'"
    />
  </div>
</template>

<style scoped>
.route-loading-indicator.is-loading {
  width: 36%;
  animation: route-loading 1.05s cubic-bezier(0.4, 0, 0.2, 1) infinite;
}

.route-loading-indicator.is-completing {
  left: 0;
  width: 100%;
  transform: none;
  transition: width 140ms ease-out;
}

@keyframes route-loading {
  0% {
    transform: translateX(-110%);
  }
  100% {
    transform: translateX(310%);
  }
}

@media (prefers-reduced-motion: reduce) {
  .route-loading-indicator.is-loading {
    left: 0;
    width: 70%;
    animation: none;
  }

  .route-loading-indicator.is-completing {
    transition: none;
  }
}
</style>
