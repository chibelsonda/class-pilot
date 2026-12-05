import { z } from 'zod';

const publicEnvSchema = z.object({
  VITE_APP_NAME: z.string().trim().min(1).default('ClassPilot'),
  VITE_APP_ENV: z.enum(['development', 'test', 'staging', 'production']).default('development'),
  VITE_AUTH_ENABLED: z
    .enum(['true', 'false'])
    .default('true')
    .transform((value) => value === 'true'),
  VITE_ADVANCED_SOLVER_AVAILABLE: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BROWSER_SOLVER_AVAILABLE: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_API_URL: z.string().url().or(z.literal('')).optional(),
  VITE_BACKEND_SCHOOLS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_DASHBOARD_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_RESOURCES_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_TEACHERS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_PERIODS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_READINESS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_SCHEDULING_INPUTS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_POLICIES_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_GENERATION_JOBS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_SCHEDULES_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_SUBSCRIPTIONS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_PLATFORM_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_MEMBERS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_ACADEMIC_CONFIGURATION_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_NOTIFICATIONS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_SCHOOL_PROFILE_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_TEACHER_PORTAL_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_SUBSTITUTIONS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
  VITE_BACKEND_IMPORTS_ENABLED: z
    .enum(['true', 'false'])
    .default('false')
    .transform((value) => value === 'true'),
});

export const env = publicEnvSchema.parse(import.meta.env);
export const isBackendConfigured = Boolean(env.VITE_BACKEND_API_URL);
export const isAuthConfigured = isBackendConfigured && env.VITE_AUTH_ENABLED;
export const isAdvancedSolverAvailable = env.VITE_ADVANCED_SOLVER_AVAILABLE;
export const isBrowserSolverAvailable = env.VITE_BROWSER_SOLVER_AVAILABLE;
export const isBackendSchoolsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_SCHOOLS_ENABLED,
);
export const isBackendDashboardEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_DASHBOARD_ENABLED,
);
export const isBackendResourcesEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_RESOURCES_ENABLED,
);
export const isBackendTeachersEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_TEACHERS_ENABLED,
);
export const isBackendPeriodsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_PERIODS_ENABLED,
);
export const isBackendReadinessEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_READINESS_ENABLED,
);
export const isBackendSchedulingInputsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_SCHEDULING_INPUTS_ENABLED,
);
export const isBackendPoliciesEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_POLICIES_ENABLED,
);
export const isBackendGenerationJobsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_GENERATION_JOBS_ENABLED,
);
export const isBackendSchedulesEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_SCHEDULES_ENABLED,
);
export const isBackendSubscriptionsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_SUBSCRIPTIONS_ENABLED,
);
export const isBackendPlatformEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_PLATFORM_ENABLED,
);
export const isBackendMembersEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_MEMBERS_ENABLED,
);
export const isBackendAcademicConfigurationEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_ACADEMIC_CONFIGURATION_ENABLED,
);
export const isBackendNotificationsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_NOTIFICATIONS_ENABLED,
);
export const isBackendSchoolProfileEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_SCHOOL_PROFILE_ENABLED,
);
export const isBackendTeacherPortalEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_TEACHER_PORTAL_ENABLED,
);
export const isBackendSubstitutionsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_SUBSTITUTIONS_ENABLED,
);
export const isBackendImportsEnabled = Boolean(
  env.VITE_BACKEND_API_URL && env.VITE_BACKEND_IMPORTS_ENABLED,
);
