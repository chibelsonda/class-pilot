import { computed, ref } from 'vue';
import { defineStore } from 'pinia';
import type { UUID } from '@/shared/schemas/identifiers';
import {
  listAccessibleSchools,
  type SchoolContextDto,
} from '@/features/schools/services/schoolsService';

const STORAGE_KEY = 'classpilot.active-school-uuid';

export const useContextStore = defineStore('context', () => {
  const activeSchoolUuid = ref<UUID | null>(null);
  const activeSchoolYearUuid = ref<UUID | null>(null);
  const activeTermUuid = ref<UUID | null>(null);
  const schools = ref<SchoolContextDto[]>([]);
  const schoolsLoading = ref(false);
  const schoolsLoaded = ref(false);
  const sidebarCollapsed = ref(false);

  const hasAcademicContext = computed(() =>
    Boolean(activeSchoolUuid.value && activeSchoolYearUuid.value && activeTermUuid.value),
  );
  const activeSchool = computed(
    () => schools.value.find((school) => school.school_uuid === activeSchoolUuid.value) ?? null,
  );

  function selectSchool(schoolUuid: UUID): void {
    const selected = schools.value.find((school) => school.school_uuid === schoolUuid);
    if (!selected) throw new Error('The selected school is not available to this account.');
    activeSchoolUuid.value = selected.school_uuid;
    activeSchoolYearUuid.value = selected.school_year_uuid;
    activeTermUuid.value = selected.academic_term_uuid;
    window.localStorage.setItem(STORAGE_KEY, selected.school_uuid);
  }

  async function loadSchools(preferredSchoolUuid?: UUID): Promise<void> {
    schoolsLoading.value = true;
    try {
      schools.value = await listAccessibleSchools();
      const remembered = preferredSchoolUuid ?? window.localStorage.getItem(STORAGE_KEY);
      const selected =
        schools.value.find((school) => school.school_uuid === remembered) ?? schools.value[0];
      if (selected) selectSchool(selected.school_uuid);
      else clearTenantContext();
    } finally {
      schoolsLoading.value = false;
      schoolsLoaded.value = true;
    }
  }

  function clearTenantContext(): void {
    activeSchoolUuid.value = null;
    activeSchoolYearUuid.value = null;
    activeTermUuid.value = null;
    schools.value = [];
    schoolsLoaded.value = false;
    window.localStorage.removeItem(STORAGE_KEY);
  }

  return {
    activeSchoolUuid,
    activeSchoolYearUuid,
    activeTermUuid,
    schools,
    schoolsLoading,
    schoolsLoaded,
    activeSchool,
    sidebarCollapsed,
    hasAcademicContext,
    selectSchool,
    loadSchools,
    clearTenantContext,
  };
});
