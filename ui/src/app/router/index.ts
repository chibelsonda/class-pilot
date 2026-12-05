import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router';
import { useAuthStore } from '@/features/auth/stores/auth';
import { useContextStore } from '@/features/settings/stores/context';
import { isAuthConfigured, isBackendPlatformEnabled } from '@/shared/lib/env';
import { safeInternalRedirect } from '@/features/auth/lib/redirect';
import { hasPlatformAccess } from '@/features/super-admin/services/platformService';
import {
  completeNavigationProgress,
  startNavigationProgress,
} from '@/app/router/navigationProgress';

export const routes: RouteRecordRaw[] = [
  {
    path: '/',
    component: () => import('@/app/layouts/AppLayout.vue'),
    meta: { requiresAuth: true },
    children: [
      {
        path: '',
        name: 'dashboard',
        component: () => import('@/features/dashboard/pages/DashboardPage.vue'),
        meta: { contentWidth: 'standard' },
      },
      {
        path: 'scheduler',
        name: 'scheduler',
        component: () => import('@/features/scheduler/pages/ScheduleGeneratorPage.vue'),
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'shifts',
        name: 'shifts',
        component: () => import('@/features/scheduling-inputs/pages/SchedulingInputsPage.vue'),
        props: { kind: 'shifts' },
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'teacher-availability',
        name: 'teacher-availability',
        component: () => import('@/features/scheduling-inputs/pages/SchedulingInputsPage.vue'),
        props: { kind: 'availability' },
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'teaching-assignments',
        name: 'teaching-assignments',
        component: () => import('@/features/scheduling-inputs/pages/SchedulingInputsPage.vue'),
        props: { kind: 'assignments' },
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'scheduling-readiness',
        name: 'scheduling-readiness',
        component: () => import('@/features/scheduling-inputs/pages/SchedulingInputsPage.vue'),
        props: { kind: 'readiness' },
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'scheduling-policies',
        name: 'scheduling-policies',
        component: () => import('@/features/scheduling-policies/pages/SchedulingPoliciesPage.vue'),
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'timetable',
        name: 'timetable',
        component: () => import('@/features/timetable/pages/TimetablePage.vue'),
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'schedule-views',
        name: 'schedule-views',
        component: () => import('@/features/schedule-views/pages/ScheduleViewsPage.vue'),
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'teacher-portal',
        name: 'teacher-portal',
        component: () => import('@/features/teacher-portal/pages/TeacherPortalPage.vue'),
        meta: { allowedRoles: ['teacher'], contentWidth: 'wide' },
      },
      {
        path: 'substitutions',
        name: 'substitutions',
        component: () => import('@/features/substitutions/pages/SubstitutionsPage.vue'),
        meta: {
          contentWidth: 'wide',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'teachers',
        name: 'teachers',
        component: () => import('@/features/teachers/pages/TeachersPage.vue'),
        meta: {
          contentWidth: 'wide',
          allowedRoles: ['school_administrator', 'school_scheduler', 'principal'],
        },
      },
      {
        path: 'departments',
        name: 'departments',
        component: () => import('@/features/departments/pages/DepartmentsPage.vue'),
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'school-years',
        name: 'school-years',
        component: () => import('@/features/academic-periods/pages/AcademicPeriodsPage.vue'),
        props: { kind: 'school-years' },
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'academic-terms',
        name: 'academic-terms',
        component: () => import('@/features/academic-periods/pages/AcademicPeriodsPage.vue'),
        props: { kind: 'academic-terms' },
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'grade-levels',
        name: 'grade-levels',
        component: () => import('@/features/academic-config/pages/AcademicConfigurationPage.vue'),
        props: { kind: 'grade-levels' },
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'curricula',
        name: 'curricula',
        component: () => import('@/features/academic-config/pages/AcademicConfigurationPage.vue'),
        props: { kind: 'curricula' },
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'learning-groups',
        name: 'learning-groups',
        component: () => import('@/features/academic-config/pages/AcademicConfigurationPage.vue'),
        props: { kind: 'learning-groups' },
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'subjects',
        name: 'subjects',
        component: () => import('@/features/subjects/pages/SubjectsPage.vue'),
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'sections',
        name: 'sections',
        component: () => import('@/features/sections/pages/SectionsPage.vue'),
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'rooms',
        name: 'rooms',
        component: () => import('@/features/rooms/pages/RoomsPage.vue'),
        meta: {
          contentWidth: 'standard',
          allowedRoles: [
            'school_administrator',
            'school_scheduler',
            'principal',
            'department_head',
          ],
        },
      },
      {
        path: 'members',
        name: 'members',
        component: () => import('@/features/members/pages/MembersPage.vue'),
        meta: { allowedRoles: ['school_administrator'], contentWidth: 'wide' },
      },
      {
        path: 'settings',
        name: 'settings',
        component: () => import('@/features/settings/pages/SettingsPage.vue'),
        meta: { contentWidth: 'standard' },
      },
      {
        path: 'imports',
        name: 'imports',
        component: () => import('@/features/imports/pages/ImportsPage.vue'),
        meta: {
          contentWidth: 'wide',
          allowedRoles: ['school_administrator', 'school_scheduler', 'principal'],
        },
      },
      {
        path: 'subscription',
        name: 'subscription',
        component: () => import('@/features/subscriptions/pages/SubscriptionPage.vue'),
        meta: {
          contentWidth: 'standard',
          allowedRoles: ['school_administrator', 'school_scheduler', 'principal'],
        },
      },
    ],
  },
  {
    path: '/auth',
    name: 'auth',
    component: () => import('@/features/auth/pages/AuthPage.vue'),
    meta: { guestOnly: true },
  },
  {
    path: '/forgot-password',
    name: 'forgot-password',
    component: () => import('@/features/auth/pages/ForgotPasswordPage.vue'),
  },
  {
    path: '/reset-password',
    name: 'reset-password',
    component: () => import('@/features/auth/pages/ResetPasswordPage.vue'),
  },
  {
    path: '/onboarding',
    name: 'onboarding',
    component: () => import('@/features/schools/pages/OnboardingPage.vue'),
    meta: { requiresAuth: true },
  },
  {
    path: '/platform',
    name: 'platform-admin',
    component: () => import('@/features/super-admin/pages/PlatformAdminPage.vue'),
    meta: { requiresAuth: true, platformAdmin: true, contentWidth: 'wide' },
  },
  { path: '/:pathMatch(.*)*', redirect: '/' },
];

export const router = createRouter({ history: createWebHistory(), routes });

router.beforeEach(() => {
  startNavigationProgress();
  return true;
});

router.afterEach(() => completeNavigationProgress());
router.onError(() => completeNavigationProgress());

router.beforeEach(async (to) => {
  if (!isAuthConfigured) {
    if (to.name === 'auth' || to.name === 'onboarding') return { name: 'dashboard' };
    return true;
  }

  // Public recovery pages must remain usable without a session. In particular,
  // do not probe the refresh cookie on these routes: an anonymous visitor is
  // expected to receive 401 from /auth/refresh, which only adds console noise.
  const requiresAuthInitialization = Boolean(
    to.meta.requiresAuth || to.meta.guestOnly || to.meta.platformAdmin,
  );
  if (!requiresAuthInitialization) return true;

  const auth = useAuthStore();
  await auth.initialize();

  if (to.meta.guestOnly && auth.isAuthenticated && auth.authEvent !== 'PASSWORD_RECOVERY') {
    const requestedPath = safeInternalRedirect(to.query.redirect);
    if (requestedPath) return requestedPath;
    return { name: 'dashboard' };
  }
  if (to.meta.requiresAuth && !auth.isAuthenticated) {
    return { name: 'auth', query: { redirect: to.fullPath } };
  }

  if (to.meta.platformAdmin && auth.isAuthenticated) {
    if (!isBackendPlatformEnabled) return { name: 'dashboard' };
    if (await hasPlatformAccess()) return true;
    return { name: 'dashboard' };
  }

  if (to.meta.requiresAuth && auth.isAuthenticated) {
    const context = useContextStore();
    if (!context.schoolsLoaded) await context.loadSchools();
    if (to.name !== 'onboarding' && context.schools.length === 0) return { name: 'onboarding' };
    const allowedRoles = to.meta.allowedRoles;
    if (
      allowedRoles &&
      !context.activeSchool?.role_codes.some((role) => allowedRoles.includes(role))
    ) {
      return { name: 'dashboard' };
    }
  }

  return true;
});
