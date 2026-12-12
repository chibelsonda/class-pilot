import { computed, ref } from 'vue';
import { useQueryClient } from '@tanstack/vue-query';
import { useContextStore } from '@/features/settings/stores/context';
import { useConfirmationDialog } from '@/shared/composables/useConfirmationDialog';
import { useToast } from '@/shared/composables/useToast';

export function useSchedulingInputContext() {
  const context = useContextStore();
  const queryClient = useQueryClient();
  const toast = useToast();
  const { requestConfirmation } = useConfirmationDialog();
  const submissionError = ref<string | null>(null);
  const schoolUuid = computed(() => context.activeSchoolUuid);
  const schoolYearUuid = computed(() => context.activeSchoolYearUuid);
  const termUuid = computed(() => context.activeTermUuid);
  const canManage = computed(
    () =>
      context.activeSchool?.role_codes.some(
        (role) => role === 'school_administrator' || role === 'school_scheduler',
      ) ?? false,
  );

  async function refresh(...roots: string[]): Promise<void> {
    const school = schoolUuid.value;
    await Promise.all(
      [...roots, 'scheduling-readiness', 'schedule-versions'].map((root) =>
        queryClient.invalidateQueries({ queryKey: [root, school] }),
      ),
    );
  }

  async function confirmArchive(
    archive: (schoolUuid: string, uuid: string) => Promise<unknown>,
    uuid: string,
    ...roots: string[]
  ): Promise<void> {
    const school = schoolUuid.value;
    if (!school) return;
    const confirmed = await requestConfirmation({
      title: 'Archive this record?',
      message: 'Historical references will be preserved.',
      confirmLabel: 'Archive',
      tone: 'danger',
    });
    if (!confirmed || school !== schoolUuid.value) return;
    try {
      await archive(school, uuid);
      toast.success('Record archived.');
      await refresh(...roots);
    } catch (error) {
      submissionError.value =
        error instanceof Error ? error.message : 'The record could not be archived.';
    }
  }

  return {
    context,
    schoolUuid,
    schoolYearUuid,
    termUuid,
    canManage,
    toast,
    submissionError,
    confirmArchive,
    refresh,
  };
}
