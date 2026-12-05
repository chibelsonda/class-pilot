<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref } from 'vue';
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { Menu, MenuButton, MenuItem, MenuItems, TransitionRoot } from '@headlessui/vue';
import { useMediaQuery } from '@vueuse/core';
import {
  BookOpen,
  Building2,
  CalendarCheck2,
  CalendarClock,
  CalendarDays,
  CalendarRange,
  ChevronDown,
  CircleHelp,
  Clock3,
  ClipboardList,
  CreditCard,
  FileUp,
  GraduationCap,
  LayoutDashboard,
  LibraryBig,
  Layers3,
  ListTree,
  LogOut,
  Menu as MenuIcon,
  Moon,
  PanelLeftClose,
  PanelLeftOpen,
  Settings,
  ShieldCheck,
  Sparkles,
  School,
  Sun,
  Users,
  UserRoundCheck,
  UsersRound,
  X,
} from 'lucide-vue-next';
import { useContextStore } from '@/features/settings/stores/context';
import { useTheme } from '@/features/settings/composables/useTheme';
import {
  env,
  isAuthConfigured,
  isBackendNotificationsEnabled,
  isBackendPlatformEnabled,
  isBackendSchoolProfileEnabled,
} from '@/shared/lib/env';
import { useAuthStore } from '@/features/auth/stores/auth';
import NotificationCenter from '@/features/notifications/components/NotificationCenter.vue';
import RouteLoadingBar from '@/app/layouts/RouteLoadingBar.vue';
import { hasPlatformAccess } from '@/features/super-admin/services/platformService';
import { useMediaObjectUrl } from '@/shared/composables/useMediaObjectUrl';
import { contentWidthClasses, resolveContentWidth } from '@/app/layouts/contentLayout';
import { getSchoolProfile, schoolLogoUrl } from '@/features/settings/services/schoolProfileService';
import SchoolBrandMark from './SchoolBrandMark.vue';

const route = useRoute();
const router = useRouter();
const queryClient = useQueryClient();
const context = useContextStore();
const auth = useAuthStore();
const { isDark, toggleTheme } = useTheme();
const mobileOpen = ref(false);
const mobileTrigger = ref<HTMLButtonElement | null>(null);
const mobileCloseButton = ref<HTMLButtonElement | null>(null);
const sidebarScrolling = ref(false);
let sidebarScrollTimer: ReturnType<typeof setTimeout> | null = null;
const isDesktop = useMediaQuery('(min-width: 1024px)');
const navigationHidden = computed(() => !isDesktop.value && !mobileOpen.value);
const mobileNavigationModal = computed(() => !isDesktop.value && mobileOpen.value);
const platformAccess = ref(false);
const schedulingManagerRoles = [
  'school_administrator',
  'school_scheduler',
  'principal',
  'department_head',
];

const sidebarSchoolProfileQuery = useQuery({
  queryKey: computed(() => ['school-profile', context.activeSchoolUuid]),
  queryFn: () => {
    if (!context.activeSchoolUuid) throw new Error('Select a school before loading its profile.');
    return getSchoolProfile(context.activeSchoolUuid);
  },
  enabled: computed(() => Boolean(isBackendSchoolProfileEnabled && context.activeSchoolUuid)),
  staleTime: 5 * 60 * 1000,
});
const sidebarSchoolLogoPath = computed(() =>
  context.activeSchoolUuid
    ? schoolLogoUrl(
        context.activeSchoolUuid,
        sidebarSchoolProfileQuery.data.value?.logo_asset_uuid ?? null,
      )
    : null,
);
const { objectUrl: sidebarSchoolLogoUrl } = useMediaObjectUrl(sidebarSchoolLogoPath);

onMounted(async () => {
  if (isBackendPlatformEnabled) {
    platformAccess.value = await hasPlatformAccess();
  }
});

onBeforeUnmount(() => {
  if (sidebarScrollTimer) clearTimeout(sidebarScrollTimer);
});

function handleSidebarScroll(): void {
  sidebarScrolling.value = true;
  if (sidebarScrollTimer) clearTimeout(sidebarScrollTimer);
  sidebarScrollTimer = setTimeout(() => {
    sidebarScrolling.value = false;
    sidebarScrollTimer = null;
  }, 700);
}

const nav = computed(() => [
  { label: 'Overview', items: [{ name: 'Dashboard', route: 'dashboard', icon: LayoutDashboard }] },
  {
    label: 'School management',
    items: [
      ...(isAuthConfigured &&
      context.activeSchool?.role_codes.some((role) =>
        ['school_administrator', 'school_scheduler', 'principal', 'department_head'].includes(role),
      )
        ? [
            { name: 'School Years', route: 'school-years', icon: CalendarRange },
            { name: 'Academic Terms', route: 'academic-terms', icon: CalendarDays },
            { name: 'Grade Levels', route: 'grade-levels', icon: GraduationCap },
            { name: 'Curricula', route: 'curricula', icon: Layers3 },
            { name: 'Departments', route: 'departments', icon: LibraryBig },
            { name: 'Teachers', route: 'teachers', icon: Users },
            { name: 'Subjects', route: 'subjects', icon: BookOpen },
            { name: 'Sections', route: 'sections', icon: UsersRound },
            { name: 'Learning Groups', route: 'learning-groups', icon: ListTree },
            { name: 'Classrooms', route: 'rooms', icon: Building2 },
          ]
        : []),
      ...(context.activeSchool?.role_codes.includes('school_administrator')
        ? [{ name: 'Members', route: 'members', icon: School }]
        : []),
    ],
  },
  {
    label: 'Scheduling',
    items: [
      ...(!isAuthConfigured ||
      context.activeSchool?.role_codes.some((role) => schedulingManagerRoles.includes(role))
        ? [
            { name: 'Shifts and Time Slots', route: 'shifts', icon: CalendarClock },
            { name: 'Teacher Availability', route: 'teacher-availability', icon: CalendarCheck2 },
            { name: 'Teaching Assignments', route: 'teaching-assignments', icon: ClipboardList },
            { name: 'Policy Profiles', route: 'scheduling-policies', icon: ShieldCheck },
            { name: 'Readiness Checks', route: 'scheduling-readiness', icon: CircleHelp },
            { name: 'Generate Schedule', route: 'scheduler', icon: Sparkles },
            { name: 'Master Timetable', route: 'timetable', icon: CalendarDays },
            { name: 'Schedule Views', route: 'schedule-views', icon: CalendarRange },
            { name: 'Substitutions', route: 'substitutions', icon: UserRoundCheck },
          ]
        : []),
      ...(context.activeSchool?.role_codes.includes('teacher')
        ? [{ name: 'My Teaching Program', route: 'teacher-portal', icon: GraduationCap }]
        : []),
    ],
  },
  {
    label: 'Administration',
    items: [
      { name: 'Settings', route: 'settings', icon: Settings },
      ...(context.activeSchool?.role_codes.some((role) =>
        ['school_administrator', 'school_scheduler', 'principal'].includes(role),
      )
        ? [
            { name: 'Data Imports', route: 'imports', icon: FileUp },
            { name: 'Subscription', route: 'subscription', icon: CreditCard },
          ]
        : []),
    ],
  },
]);

const currentTitle = computed(() => {
  for (const group of nav.value) {
    const item = group.items.find((candidate) => candidate.route === route.name);
    if (item) return item.name;
  }
  return 'Class scheduling';
});

const contentWidth = computed(() => resolveContentWidth(route.meta.contentWidth));
const contentWidthClass = computed(() => contentWidthClasses[contentWidth.value]);

async function openMobile(): Promise<void> {
  mobileOpen.value = true;
  await nextTick();
  mobileCloseButton.value?.focus();
}

async function closeMobile(): Promise<void> {
  const restoreFocus = mobileNavigationModal.value;
  mobileOpen.value = false;
  if (restoreFocus) {
    await nextTick();
    mobileTrigger.value?.focus();
  }
}

async function changeSchool(event: Event): Promise<void> {
  const schoolUuid = (event.target as HTMLSelectElement).value;
  context.selectSchool(schoolUuid);
  queryClient.clear();
  await router.push({ name: 'dashboard' });
}

async function signOut(): Promise<void> {
  await auth.signOut();
  context.clearTenantContext();
  queryClient.clear();
  await router.replace({ name: 'auth' });
}
</script>

<template>
  <div class="min-h-screen dark:bg-[#0d0d0d]">
    <a
      href="#main-content"
      :inert="mobileNavigationModal"
      class="sr-only z-50 rounded-md bg-white p-3 focus:not-sr-only focus:fixed focus:left-3 focus:top-3"
    >
      Skip to content
    </a>

    <TransitionRoot
      :show="mobileOpen"
      enter="transition-opacity duration-200"
      enter-from="opacity-0"
      enter-to="opacity-100"
      leave="transition-opacity duration-150"
      leave-from="opacity-100"
      leave-to="opacity-0"
    >
      <button
        tabindex="-1"
        class="fixed inset-0 z-40 bg-slate-950/50 lg:hidden"
        aria-label="Close navigation"
        @click="closeMobile"
      />
    </TransitionRoot>

    <aside
      aria-label="Application navigation"
      :role="mobileNavigationModal ? 'dialog' : undefined"
      :aria-modal="mobileNavigationModal || undefined"
      :aria-hidden="navigationHidden || undefined"
      :inert="navigationHidden"
      class="sidebar-shell fixed inset-y-0 left-0 z-50 flex border-r border-slate-200/80 bg-white transition-all duration-200 dark:border-white/5 dark:bg-[#121212] lg:translate-x-0"
      :class="[
        mobileOpen ? 'translate-x-0' : '-translate-x-full',
        context.sidebarCollapsed ? 'w-[84px]' : 'w-64',
      ]"
      @keydown.esc="closeMobile"
    >
      <div class="flex min-w-0 flex-1 flex-col">
        <div
          class="flex h-[60px] items-center border-b border-slate-100 px-5 dark:border-white/5"
          :class="context.sidebarCollapsed ? 'justify-center px-3' : 'justify-between'"
        >
          <RouterLink
            :to="{ name: 'dashboard' }"
            :aria-label="`Go to ${context.activeSchool?.name ?? env.VITE_APP_NAME} dashboard`"
            class="flex min-w-0 items-center gap-3 rounded-lg focus-visible:outline focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-brand-600"
            :class="context.sidebarCollapsed ? 'justify-center' : ''"
            @click="closeMobile"
          >
            <SchoolBrandMark
              :logo-url="sidebarSchoolLogoUrl"
              :school-name="context.activeSchool?.name ?? env.VITE_APP_NAME"
            />
            <span v-if="!context.sidebarCollapsed" class="min-w-0">
              <span
                class="block truncate text-base font-bold tracking-tight text-slate-900 dark:text-white xl:text-sm"
                >{{ env.VITE_APP_NAME }}</span
              >
              <span
                class="block text-[11px] font-normal uppercase tracking-[0.14em] text-brand-700 dark:text-brand-400 xl:text-[10px]"
                >Schedule studio</span
              >
            </span>
          </RouterLink>
          <button
            ref="mobileCloseButton"
            class="rounded-lg p-2 text-slate-500 hover:bg-slate-100 dark:hover:bg-[#1a1a1a] lg:hidden"
            aria-label="Close navigation"
            @click="closeMobile"
          >
            <X :size="20" />
          </button>
        </div>

        <nav
          class="sidebar-scroll-area flex-1 overflow-y-auto px-3 py-5"
          :class="{ 'is-scrolling': sidebarScrolling }"
          aria-label="Primary navigation"
          @scroll.passive="handleSidebarScroll"
        >
          <div
            v-for="group in nav.filter((item) => item.items.length)"
            :key="group.label"
            class="mb-6"
          >
            <p
              v-if="!context.sidebarCollapsed"
              class="mb-2 px-3 text-[11px] font-normal uppercase tracking-[0.13em] text-slate-600 dark:text-slate-400 xl:text-[10px]"
            >
              {{ group.label }}
            </p>
            <div class="space-y-1">
              <RouterLink
                v-for="item in group.items"
                :key="item.route"
                :to="{ name: item.route }"
                class="group flex items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-normal text-slate-700 transition hover:bg-slate-100 hover:text-slate-950 dark:text-slate-400 dark:hover:bg-[#1a1a1a] dark:hover:text-white xl:text-[13px]"
                :class="{
                  '!bg-brand-50 !text-brand-800 dark:!bg-brand-950 dark:!text-brand-300':
                    route.name === item.route,
                  'justify-center': context.sidebarCollapsed,
                }"
                :title="context.sidebarCollapsed ? item.name : undefined"
                @click="closeMobile"
              >
                <component
                  :is="item.icon"
                  :size="19"
                  :stroke-width="route.name === item.route ? 2.3 : 1.8"
                  aria-hidden="true"
                />
                <span :class="{ 'sr-only': context.sidebarCollapsed }">{{ item.name }}</span>
              </RouterLink>
            </div>
          </div>
        </nav>

        <div class="border-t border-slate-100 p-3 dark:border-white/5">
          <button
            class="hidden w-full items-center gap-3 rounded-lg px-3 py-2.5 text-sm font-normal text-slate-700 hover:bg-slate-100 dark:text-slate-400 dark:hover:bg-[#1a1a1a] lg:flex xl:text-[13px]"
            :class="{ 'justify-center': context.sidebarCollapsed }"
            :aria-label="context.sidebarCollapsed ? 'Expand sidebar' : 'Collapse sidebar'"
            :aria-expanded="!context.sidebarCollapsed"
            @click="context.sidebarCollapsed = !context.sidebarCollapsed"
          >
            <PanelLeftOpen v-if="context.sidebarCollapsed" :size="19" />
            <PanelLeftClose v-else :size="19" />
            <span v-if="!context.sidebarCollapsed">Collapse Sidebar</span>
          </button>
        </div>
      </div>
    </aside>

    <div
      :aria-hidden="mobileNavigationModal || undefined"
      :inert="mobileNavigationModal"
      class="transition-[margin] duration-200"
      :class="context.sidebarCollapsed ? 'lg:ml-[84px]' : 'lg:ml-64'"
    >
      <header
        class="sticky top-0 z-30 flex h-[60px] items-center border-b border-slate-200/70 bg-white/90 px-4 backdrop-blur-xl dark:border-white/5 dark:bg-[#121212]/95 sm:px-6 lg:px-8 xl:px-10 2xl:px-12"
      >
        <div
          data-layout-header
          :data-content-width="contentWidth"
          class="mx-auto flex w-full items-center justify-between"
          :class="contentWidthClass"
        >
          <div class="flex min-w-0 flex-1 items-center gap-3">
            <button
              ref="mobileTrigger"
              class="rounded-lg p-2 text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800 lg:hidden"
              aria-label="Open navigation"
              @click="openMobile"
            >
              <MenuIcon :size="21" />
            </button>
            <div class="min-w-0">
              <p class="truncate text-base font-bold text-slate-950 dark:text-white">
                {{ currentTitle }}
              </p>
              <div class="mt-0.5 hidden items-center gap-1.5 text-xs text-slate-500 sm:flex">
                <Clock3 :size="13" aria-hidden="true" />
                <span>Asia/Manila</span>
              </div>
            </div>
            <label
              v-if="isAuthConfigured && context.schools.length"
              class="hidden min-w-0 sm:block"
            >
              <span class="sr-only">Active school</span>
              <select
                :value="context.activeSchoolUuid ?? ''"
                class="max-w-56 rounded-lg border border-slate-200 bg-slate-50 py-2 pl-3 pr-8 text-sm font-semibold text-slate-800 dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
                @change="changeSchool"
              >
                <option
                  v-for="schoolItem in context.schools"
                  :key="schoolItem.school_uuid"
                  :value="schoolItem.school_uuid"
                >
                  {{ schoolItem.name }}
                </option>
              </select>
            </label>
          </div>

          <div class="flex shrink-0 items-center gap-1 sm:gap-2">
            <button
              class="rounded-lg p-2.5 text-slate-500 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800"
              :aria-label="isDark ? 'Use light theme' : 'Use dark theme'"
              @click="toggleTheme()"
            >
              <Sun v-if="isDark" :size="19" />
              <Moon v-else :size="19" />
            </button>
            <NotificationCenter v-if="isBackendNotificationsEnabled" />

            <Menu as="div" class="relative ml-1">
              <MenuButton
                class="flex items-center gap-2 rounded-lg p-1.5 hover:bg-slate-100 dark:hover:bg-slate-800"
                :aria-label="`Open account menu for ${isAuthConfigured ? auth.displayName : 'local workspace'}`"
              >
                <span
                  class="grid size-8 place-items-center rounded-full bg-brand-600 text-xs font-bold text-white ring-2 ring-brand-100 dark:ring-brand-900"
                  >{{ isAuthConfigured ? auth.initials : 'CS' }}</span
                >
                <ChevronDown :size="15" class="hidden text-slate-400 sm:block" />
              </MenuButton>
              <TransitionRoot
                enter="transition duration-100"
                enter-from="scale-95 opacity-0"
                enter-to="scale-100 opacity-100"
                leave="transition duration-75"
                leave-from="scale-100 opacity-100"
                leave-to="scale-95 opacity-0"
              >
                <MenuItems
                  class="absolute right-0 mt-2 w-56 origin-top-right rounded-xl border border-slate-200 bg-white p-1.5 shadow-xl focus:outline-none dark:border-slate-700 dark:bg-slate-900"
                >
                  <div class="px-3 py-2">
                    <p class="truncate text-sm font-bold text-slate-900 dark:text-white">
                      {{ isAuthConfigured ? auth.displayName : 'Local workspace' }}
                    </p>
                    <p class="truncate text-xs text-slate-500">
                      {{
                        isAuthConfigured
                          ? auth.user?.email
                          : 'Configure the ClassPilot backend to sign in'
                      }}
                    </p>
                  </div>
                  <MenuItem v-if="isBackendSchoolProfileEnabled" v-slot="{ active }">
                    <RouterLink
                      :to="{ name: 'settings' }"
                      class="flex items-center gap-2 rounded-lg px-3 py-2 text-sm text-slate-700 dark:text-slate-200"
                      :class="{ 'bg-slate-100 dark:bg-slate-800': active }"
                      ><Settings :size="16" /> Configuration</RouterLink
                    >
                  </MenuItem>
                  <MenuItem v-if="isAuthConfigured" v-slot="{ active }">
                    <RouterLink
                      :to="{ name: 'onboarding' }"
                      class="flex items-center gap-2 rounded-lg px-3 py-2 text-sm text-slate-700 dark:text-slate-200"
                      :class="{ 'bg-slate-100 dark:bg-slate-800': active }"
                      ><School :size="16" /> Add or join a school</RouterLink
                    >
                  </MenuItem>
                  <MenuItem v-if="platformAccess" v-slot="{ active }">
                    <RouterLink
                      :to="{ name: 'platform-admin' }"
                      class="flex items-center gap-2 rounded-lg px-3 py-2 text-sm text-slate-700 dark:text-slate-200"
                      :class="{ 'bg-slate-100 dark:bg-slate-800': active }"
                      ><ShieldCheck :size="16" /> Platform administration</RouterLink
                    >
                  </MenuItem>
                  <MenuItem v-slot="{ active }">
                    <a
                      href="/docs"
                      target="_blank"
                      rel="noreferrer"
                      class="flex items-center gap-2 rounded-lg px-3 py-2 text-sm text-slate-700 dark:text-slate-200"
                      :class="{ 'bg-slate-100 dark:bg-slate-800': active }"
                      ><CircleHelp :size="16" /> ClassPilot documentation</a
                    >
                  </MenuItem>
                  <MenuItem v-if="isAuthConfigured" v-slot="{ active }">
                    <button
                      type="button"
                      class="flex w-full items-center gap-2 rounded-lg px-3 py-2 text-sm text-red-700 dark:text-red-300"
                      :class="{ 'bg-red-50 dark:bg-red-950': active }"
                      @click="signOut"
                    >
                      <LogOut :size="16" /> Sign out
                    </button>
                  </MenuItem>
                </MenuItems>
              </TransitionRoot>
            </Menu>
          </div>
        </div>
        <RouteLoadingBar />
      </header>

      <main
        id="main-content"
        tabindex="-1"
        class="w-full px-4 py-6 sm:px-6 lg:px-8 lg:py-8 xl:px-10 2xl:px-12"
      >
        <div
          data-layout-content
          :data-content-width="contentWidth"
          class="mx-auto w-full"
          :class="contentWidthClass"
        >
          <RouterView />
        </div>
      </main>
    </div>
  </div>
</template>
