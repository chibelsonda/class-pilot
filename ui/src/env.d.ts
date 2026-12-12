/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_APP_NAME?: string;
  readonly VITE_APP_ENV?: string;
  readonly VITE_SERVER_GENERATION_AVAILABLE?: string;
  readonly VITE_ADVANCED_SOLVER_AVAILABLE?: string;
  readonly VITE_BACKEND_API_URL?: string;
  readonly VITE_BACKEND_SCHOOLS_ENABLED?: string;
  readonly VITE_BACKEND_DASHBOARD_ENABLED?: string;
  readonly VITE_BACKEND_RESOURCES_ENABLED?: string;
  readonly VITE_BACKEND_TEACHERS_ENABLED?: string;
  readonly VITE_BACKEND_PERIODS_ENABLED?: string;
  readonly VITE_BACKEND_READINESS_ENABLED?: string;
  readonly VITE_BACKEND_SCHEDULING_INPUTS_ENABLED?: string;
  readonly VITE_BACKEND_POLICIES_ENABLED?: string;
  readonly VITE_BACKEND_GENERATION_JOBS_ENABLED?: string;
  readonly VITE_BACKEND_SCHEDULES_ENABLED?: string;
  readonly VITE_BACKEND_SUBSCRIPTIONS_ENABLED?: string;
  readonly VITE_BACKEND_PLATFORM_ENABLED?: string;
  readonly VITE_BACKEND_MEMBERS_ENABLED?: string;
  readonly VITE_BACKEND_ACADEMIC_CONFIGURATION_ENABLED?: string;
  readonly VITE_BACKEND_NOTIFICATIONS_ENABLED?: string;
  readonly VITE_BACKEND_SCHOOL_PROFILE_ENABLED?: string;
  readonly VITE_BACKEND_TEACHER_PORTAL_ENABLED?: string;
  readonly VITE_BACKEND_SUBSTITUTIONS_ENABLED?: string;
  readonly VITE_BACKEND_IMPORTS_ENABLED?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}

declare module '*.vue' {
  import type { DefineComponent } from 'vue';
  const component: DefineComponent<Record<string, unknown>, Record<string, unknown>, unknown>;
  export default component;
}
