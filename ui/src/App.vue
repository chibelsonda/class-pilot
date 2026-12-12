<script setup lang="ts">
import { watch } from 'vue';
import { RouterView } from 'vue-router';
import { useQueryClient } from '@tanstack/vue-query';
import { router } from '@/app/router';
import { useAuthStore } from '@/features/auth/stores/auth';
import { useTheme } from '@/features/settings/composables/useTheme';
import { useContextStore } from '@/features/settings/stores/context';
import { isAuthConfigured } from '@/shared/lib/env';
import ToastViewport from '@/shared/components/feedback/ToastViewport.vue';
import ConfirmationDialog from '@/shared/components/feedback/ConfirmationDialog.vue';

const auth = useAuthStore();
const context = useContextStore();
const queryClient = useQueryClient();
useTheme();

watch(
  () => auth.isAuthenticated,
  async (isAuthenticated, wasAuthenticated) => {
    if (!isAuthConfigured || !auth.initialized || isAuthenticated || !wasAuthenticated) return;
    context.clearTenantContext();
    queryClient.clear();
    if (router.currentRoute.value.name !== 'auth') await router.replace({ name: 'auth' });
  },
);
</script>

<template>
  <ToastViewport />
  <ConfirmationDialog />
  <RouterView />
</template>
