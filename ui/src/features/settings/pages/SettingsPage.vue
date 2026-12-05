<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue';
import { useQuery, useQueryClient } from '@tanstack/vue-query';
import { useForm } from 'vee-validate';
import {
  Building2,
  ImagePlus,
  Mail,
  MapPin,
  Pencil,
  Phone,
  Radio,
  UserRound,
} from 'lucide-vue-next';
import AppAlert from '@/shared/components/feedback/AppAlert.vue';
import FormDrawer from '@/shared/components/forms/FormDrawer.vue';
import BaseButton from '@/shared/components/ui/BaseButton.vue';
import StatusBadge from '@/shared/components/ui/StatusBadge.vue';
import { useContextStore } from '@/features/settings/stores/context';
import { useLiveUpdatesPreference } from '@/features/settings/composables/useLiveUpdatesPreference';
import { isBackendSchoolProfileEnabled } from '@/shared/lib/env';
import { toTypedSchema } from '@/shared/lib/zodVeeValidate';
import { useToast } from '@/shared/composables/useToast';
import { useMediaObjectUrl } from '@/shared/composables/useMediaObjectUrl';
import {
  schoolProfileSchema,
  schoolLogoSchema,
  type SchoolProfileValues,
  type SchoolType,
} from '../schemas/schoolProfile';
import {
  getSchoolProfile,
  removeSchoolLogo,
  saveSchoolProfile,
  schoolLogoUrl,
  uploadSchoolLogo,
} from '../services/schoolProfileService';

const context = useContextStore();
const queryClient = useQueryClient();
const drawerOpen = ref(false);
const submissionError = ref<string | null>(null);
const logoFile = ref<File | null>(null);
const logoInput = ref<HTMLInputElement | null>(null);
const isLogoDragActive = ref(false);
const localLogoPreviewUrl = ref<string | null>(null);
const logoPreviewFailed = ref(false);
const toast = useToast();
const schoolUuid = computed(() => context.activeSchoolUuid);
const { liveUpdatesEnabled } = useLiveUpdatesPreference();
const profileDataConfigured = isBackendSchoolProfileEnabled;

const schoolTypeLabels: Record<SchoolType, string> = {
  public_secondary: 'Public secondary school',
  public_integrated: 'Public integrated school',
  science_high_school: 'Science high school',
  private: 'Private school',
  laboratory: 'Laboratory school',
  other: 'Other',
};

const profileQuery = useQuery({
  queryKey: computed(() => ['school-profile', schoolUuid.value]),
  queryFn: () => {
    if (!schoolUuid.value) throw new Error('Select a school before loading its profile.');
    return getSchoolProfile(schoolUuid.value);
  },
  enabled: computed(() => Boolean(profileDataConfigured && schoolUuid.value)),
});

function defaults(): SchoolProfileValues {
  return {
    name: '',
    school_code: '',
    school_type: 'public_secondary',
    region: '',
    schools_division: '',
    district: '',
    address: '',
    school_head_name: '',
    contact_email: '',
    contact_phone: '',
    supported_grade_levels: [7, 8, 9, 10, 11, 12],
    timezone: 'Asia/Manila',
    remove_logo: false,
  };
}

const { defineField, errors, handleSubmit, isSubmitting, resetForm } = useForm({
  validationSchema: toTypedSchema(schoolProfileSchema),
  initialValues: defaults(),
});
const [name] = defineField('name');
const [schoolCode] = defineField('school_code');
const [schoolType] = defineField('school_type');
const [region] = defineField('region');
const [schoolsDivision] = defineField('schools_division');
const [district] = defineField('district');
const [address] = defineField('address');
const [schoolHeadName] = defineField('school_head_name');
const [contactEmail] = defineField('contact_email');
const [contactPhone] = defineField('contact_phone');
const [supportedGradeLevels] = defineField('supported_grade_levels');
const [timezone] = defineField('timezone');
const [removeLogo] = defineField('remove_logo');

function openEditor(): void {
  const profile = profileQuery.data.value;
  if (!profile) return;
  submissionError.value = null;
  logoFile.value = null;
  isLogoDragActive.value = false;
  logoPreviewFailed.value = false;
  if (logoInput.value) logoInput.value.value = '';
  resetForm({
    values: {
      name: profile.name,
      school_code: profile.school_code ?? '',
      school_type: profile.school_type,
      region: profile.region ?? '',
      schools_division: profile.schools_division ?? '',
      district: profile.district ?? '',
      address: profile.address ?? '',
      school_head_name: profile.school_head_name ?? '',
      contact_email: profile.contact_email ?? '',
      contact_phone: profile.contact_phone ?? '',
      supported_grade_levels: profile.supported_grade_levels,
      timezone: 'Asia/Manila',
      remove_logo: false,
    },
  });
  drawerOpen.value = true;
}

function closeDrawer(): void {
  if (isSubmitting.value) return;
  drawerOpen.value = false;
  submissionError.value = null;
  logoFile.value = null;
  isLogoDragActive.value = false;
  if (logoInput.value) logoInput.value.value = '';
}

function selectLogo(event: Event): void {
  const input = event.target;
  if (!(input instanceof HTMLInputElement)) return;
  setLogoFile(input.files?.[0] ?? null, input);
}

function openLogoPicker(): void {
  if (isSubmitting.value) return;
  logoInput.value?.click();
}

function handleLogoKeydown(event: KeyboardEvent): void {
  if (event.key !== 'Enter' && event.key !== ' ') return;
  event.preventDefault();
  openLogoPicker();
}

function handleLogoDragover(event: DragEvent): void {
  if (isSubmitting.value) return;
  event.preventDefault();
  if (event.dataTransfer) event.dataTransfer.dropEffect = 'copy';
  isLogoDragActive.value = true;
}

function handleLogoDragleave(event: DragEvent): void {
  const currentTarget = event.currentTarget;
  const relatedTarget = event.relatedTarget;
  if (
    currentTarget instanceof HTMLElement &&
    relatedTarget instanceof Node &&
    currentTarget.contains(relatedTarget)
  ) {
    return;
  }
  isLogoDragActive.value = false;
}

function handleLogoDrop(event: DragEvent): void {
  event.preventDefault();
  isLogoDragActive.value = false;
  if (isSubmitting.value) return;
  setLogoFile(event.dataTransfer?.files[0] ?? null);
}

const submitProfile = handleSubmit(async (values) => {
  const profile = profileQuery.data.value;
  if (!schoolUuid.value || !profile) return;
  submissionError.value = null;
  try {
    await saveSchoolProfile(schoolUuid.value, values);
    if (logoFile.value) {
      await uploadSchoolLogo(schoolUuid.value, logoFile.value);
    } else if (values.remove_logo) {
      await removeSchoolLogo(schoolUuid.value);
    }
    toast.success('School profile updated.');
    logoFile.value = null;
    drawerOpen.value = false;
    await queryClient.invalidateQueries({ queryKey: ['school-profile', schoolUuid.value] });
    await context.loadSchools(schoolUuid.value);
  } catch (error) {
    submissionError.value =
      error instanceof Error ? error.message : 'School profile update failed.';
  }
});

const currentLogoPath = computed(() =>
  schoolUuid.value
    ? schoolLogoUrl(schoolUuid.value, profileQuery.data.value?.logo_asset_uuid ?? null)
    : null,
);
const { objectUrl: currentLogoUrl } = useMediaObjectUrl(currentLogoPath);
const schoolLogoPreviewUrl = computed(() => localLogoPreviewUrl.value ?? currentLogoUrl.value);

function releaseLocalLogoPreview(): void {
  if (!localLogoPreviewUrl.value) return;
  URL.revokeObjectURL(localLogoPreviewUrl.value);
  localLogoPreviewUrl.value = null;
}

watch(logoFile, (file) => {
  releaseLocalLogoPreview();
  logoPreviewFailed.value = false;
  if (file) localLogoPreviewUrl.value = URL.createObjectURL(file);
});

watch(currentLogoUrl, () => {
  if (!logoFile.value) logoPreviewFailed.value = false;
});

onBeforeUnmount(releaseLocalLogoPreview);

function setLogoFile(file: File | null, input?: HTMLInputElement): void {
  if (!file) return;
  const result = schoolLogoSchema.safeParse(file);
  if (!result.success) {
    logoFile.value = null;
    submissionError.value = result.error.issues[0]?.message ?? 'The school logo is invalid.';
    if (input) input.value = '';
    return;
  }
  submissionError.value = null;
  logoFile.value = file;
}
const locationSummary = computed(() => {
  const profile = profileQuery.data.value;
  if (!profile) return 'Not configured';
  return (
    [profile.district, profile.schools_division, profile.region].filter(Boolean).join(' · ') ||
    'Not configured'
  );
});
</script>

<template>
  <section aria-labelledby="settings-title">
    <div class="flex flex-col gap-5 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <p class="mb-2 text-sm font-normal text-brand-700 dark:text-brand-400">Administration</p>
        <h1
          id="settings-title"
          class="text-3xl font-extrabold tracking-tight text-slate-950 dark:text-white"
        >
          School profile
        </h1>
        <p class="mt-3 max-w-2xl text-base leading-7 text-slate-600 dark:text-slate-400">
          Maintain the identity, location, leadership, and contact details used across schedules and
          reports.
        </p>
      </div>
      <BaseButton v-if="profileQuery.data.value?.can_manage" @click="openEditor">
        <Pencil :size="17" /> Edit profile
      </BaseButton>
    </div>

    <AppAlert v-if="profileQuery.error.value" tone="danger" class="mt-6">
      {{ profileQuery.error.value.message }}
    </AppAlert>

    <div
      v-if="profileQuery.isLoading.value"
      class="mt-8 rounded-2xl border border-slate-200 bg-white p-8 text-sm text-slate-500 dark:border-slate-800 dark:bg-slate-900"
    >
      Loading school profile…
    </div>

    <template v-else-if="profileQuery.data.value">
      <div class="mt-8 grid gap-6 xl:grid-cols-[minmax(0,1.25fr)_minmax(22rem,0.75fr)]">
        <article
          class="rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <div class="flex flex-col gap-5 sm:flex-row sm:items-center">
            <img
              v-if="currentLogoUrl"
              :src="currentLogoUrl"
              alt="School logo"
              class="size-24 rounded-2xl border border-slate-200 object-contain p-2 dark:border-slate-700"
            />
            <div
              v-else
              class="grid size-24 shrink-0 place-items-center rounded-2xl border border-dashed border-slate-300 bg-slate-50 text-slate-400 dark:border-slate-700 dark:bg-slate-950"
            >
              <Building2 :size="34" />
            </div>
            <div class="min-w-0">
              <div class="flex flex-wrap items-center gap-2">
                <h2 class="text-2xl font-semibold text-slate-950 dark:text-white">
                  {{ profileQuery.data.value.name }}
                </h2>
                <StatusBadge
                  :tone="profileQuery.data.value.status === 'active' ? 'success' : 'warning'"
                  >{{ profileQuery.data.value.status }}</StatusBadge
                >
              </div>
              <p class="mt-2 text-sm font-normal text-slate-500">
                {{ schoolTypeLabels[profileQuery.data.value.school_type] }}
                <span v-if="profileQuery.data.value.school_code">
                  · DepEd ID {{ profileQuery.data.value.school_code }}</span
                >
              </p>
              <p class="mt-2 flex items-start gap-2 text-sm text-slate-600 dark:text-slate-300">
                <MapPin :size="16" class="mt-0.5 shrink-0" />{{
                  profileQuery.data.value.address || 'Address not configured'
                }}
              </p>
            </div>
          </div>

          <dl
            class="mt-7 grid gap-px overflow-hidden rounded-xl border border-slate-200 bg-slate-200 sm:grid-cols-2 dark:border-slate-800 dark:bg-slate-800"
          >
            <div class="bg-white p-4 dark:bg-slate-900">
              <dt class="text-xs font-normal uppercase tracking-wide text-slate-400">
                Location hierarchy
              </dt>
              <dd class="mt-2 text-sm font-medium text-slate-800 dark:text-slate-100">
                {{ locationSummary }}
              </dd>
            </div>
            <div class="bg-white p-4 dark:bg-slate-900">
              <dt class="text-xs font-normal uppercase tracking-wide text-slate-400">
                Supported grades
              </dt>
              <dd class="mt-2 text-sm font-medium text-slate-800 dark:text-slate-100">
                Grades {{ profileQuery.data.value.supported_grade_levels.join(', ') }}
              </dd>
            </div>
            <div class="bg-white p-4 dark:bg-slate-900">
              <dt class="text-xs font-normal uppercase tracking-wide text-slate-400">Timezone</dt>
              <dd class="mt-2 text-sm font-medium text-slate-800 dark:text-slate-100">
                {{ profileQuery.data.value.timezone }}
              </dd>
            </div>
            <div class="bg-white p-4 dark:bg-slate-900">
              <dt class="text-xs font-normal uppercase tracking-wide text-slate-400">
                School UUID
              </dt>
              <dd class="mt-2 truncate font-mono text-xs text-slate-600 dark:text-slate-300">
                {{ profileQuery.data.value.school_uuid }}
              </dd>
            </div>
          </dl>
        </article>

        <article
          class="rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
        >
          <h2 class="text-lg font-semibold text-slate-950 dark:text-white">
            Leadership and contact
          </h2>
          <div class="mt-6 space-y-5">
            <div class="flex gap-3">
              <UserRound :size="20" class="mt-0.5 text-slate-400" />
              <div>
                <p class="text-xs font-normal uppercase tracking-wide text-slate-400">
                  School head
                </p>
                <p class="mt-1 text-sm font-medium text-slate-800 dark:text-slate-100">
                  {{ profileQuery.data.value.school_head_name || 'Not configured' }}
                </p>
              </div>
            </div>
            <div class="flex gap-3">
              <Mail :size="20" class="mt-0.5 text-slate-400" />
              <div class="min-w-0">
                <p class="text-xs font-normal uppercase tracking-wide text-slate-400">Email</p>
                <p class="mt-1 truncate text-sm font-medium text-slate-800 dark:text-slate-100">
                  {{ profileQuery.data.value.contact_email || 'Not configured' }}
                </p>
              </div>
            </div>
            <div class="flex gap-3">
              <Phone :size="20" class="mt-0.5 text-slate-400" />
              <div>
                <p class="text-xs font-normal uppercase tracking-wide text-slate-400">Phone</p>
                <p class="mt-1 text-sm font-medium text-slate-800 dark:text-slate-100">
                  {{ profileQuery.data.value.contact_phone || 'Not configured' }}
                </p>
              </div>
            </div>
          </div>
        </article>
      </div>
    </template>

    <div
      v-else-if="!profileDataConfigured"
      class="mt-8 rounded-2xl border border-amber-200 bg-amber-50 p-6 text-sm text-amber-900"
    >
      Connect the local backend to manage a school profile.
    </div>

    <article
      class="mt-8 rounded-2xl border border-slate-200 bg-white p-6 shadow-panel dark:border-slate-800 dark:bg-slate-900"
      aria-labelledby="live-collaboration-title"
    >
      <div class="flex flex-col gap-5 sm:flex-row sm:items-center sm:justify-between">
        <div class="flex gap-4">
          <span
            class="grid size-10 shrink-0 place-items-center rounded-lg bg-brand-50 text-brand-700 dark:bg-brand-950/40 dark:text-brand-300"
            aria-hidden="true"
          >
            <Radio :size="20" />
          </span>
          <div>
            <h2
              id="live-collaboration-title"
              class="text-lg font-semibold text-slate-950 dark:text-white"
            >
              Live collaboration
            </h2>
            <p
              id="live-collaboration-description"
              class="mt-1 max-w-3xl text-sm leading-6 text-slate-600 dark:text-slate-300"
            >
              Automatically refresh scheduling inputs and timetables when another signed-in user
              makes a change. Saving, conflict validation, and stale-revision protection remain
              active when this is disabled.
            </p>
          </div>
        </div>
        <div class="flex shrink-0 items-center gap-3 self-end sm:self-auto">
          <span class="text-sm font-medium text-slate-700 dark:text-slate-200">
            {{ liveUpdatesEnabled ? 'Enabled' : 'Disabled' }}
          </span>
          <button
            type="button"
            role="switch"
            :aria-checked="liveUpdatesEnabled"
            aria-labelledby="live-collaboration-title"
            aria-describedby="live-collaboration-description"
            class="relative inline-flex h-7 w-12 shrink-0 rounded-full border-2 border-transparent transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500 focus-visible:ring-offset-2 dark:focus-visible:ring-offset-slate-900"
            :class="liveUpdatesEnabled ? 'bg-brand-600' : 'bg-slate-400 dark:bg-slate-600'"
            @click="liveUpdatesEnabled = !liveUpdatesEnabled"
          >
            <span
              aria-hidden="true"
              class="pointer-events-none inline-block size-6 rounded-full bg-white shadow-sm transition-transform motion-reduce:transition-none"
              :class="liveUpdatesEnabled ? 'translate-x-5' : 'translate-x-0'"
            />
          </button>
        </div>
      </div>
    </article>

    <FormDrawer
      :open="drawerOpen"
      title="Edit school profile"
      description="Official identifiers are never generated automatically."
      :close-disabled="isSubmitting"
      @close="closeDrawer"
    >
      <form id="school-profile-form" class="space-y-6" @submit="submitProfile">
        <AppAlert v-if="submissionError" tone="danger">{{ submissionError }}</AppAlert>

        <div>
          <h3 class="text-sm font-semibold text-slate-950 dark:text-white">Identity</h3>
          <div class="mt-4 space-y-4">
            <label class="block"
              ><span class="form-label">School name</span
              ><input v-model="name" class="form-input" :aria-invalid="Boolean(errors.name)" /><span
                v-if="errors.name"
                class="form-error"
                >{{ errors.name }}</span
              ></label
            >
            <div class="grid gap-4 sm:grid-cols-2">
              <label
                ><span class="form-label"
                  >DepEd school ID <span class="font-normal text-slate-400">(official)</span></span
                ><input
                  v-model="schoolCode"
                  class="form-input"
                  autocomplete="off"
                  :aria-invalid="Boolean(errors.school_code)"
                /><span v-if="errors.school_code" class="form-error">{{
                  errors.school_code
                }}</span></label
              >
              <label
                ><span class="form-label">School type</span
                ><select
                  v-model="schoolType"
                  class="form-input"
                  :aria-invalid="Boolean(errors.school_type)"
                >
                  <option v-for="(label, value) in schoolTypeLabels" :key="value" :value="value">
                    {{ label }}
                  </option></select
                ><span v-if="errors.school_type" class="form-error">{{
                  errors.school_type
                }}</span></label
              >
            </div>
            <div class="rounded-xl border border-slate-200 p-4 dark:border-slate-700">
              <span class="form-label">School logo</span>
              <div
                role="button"
                tabindex="0"
                :aria-label="
                  logoFile
                    ? `Selected school logo: ${logoFile.name}`
                    : schoolLogoPreviewUrl && !logoPreviewFailed
                      ? 'Replace the school logo'
                      : 'Choose or drop a school logo'
                "
                aria-describedby="school-logo-help"
                :aria-disabled="isSubmitting"
                class="mt-2 rounded-xl border-2 border-dashed p-5 text-center transition-colors focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500 focus-visible:ring-offset-2 motion-reduce:transition-none dark:focus-visible:ring-offset-slate-900"
                :class="
                  isLogoDragActive
                    ? 'border-brand-600 bg-brand-50 dark:border-brand-400 dark:bg-brand-950/40'
                    : 'border-slate-300 bg-slate-50 hover:border-brand-500 hover:bg-brand-50/60 dark:border-slate-700 dark:bg-slate-950 dark:hover:border-brand-400 dark:hover:bg-brand-950/30'
                "
                @click="openLogoPicker"
                @keydown="handleLogoKeydown"
                @dragover="handleLogoDragover"
                @dragleave="handleLogoDragleave"
                @drop="handleLogoDrop"
              >
                <input
                  id="school-logo-input"
                  ref="logoInput"
                  type="file"
                  accept="image/png,image/jpeg,image/webp"
                  class="sr-only"
                  tabindex="-1"
                  aria-label="School logo file"
                  @click.stop
                  @change="selectLogo"
                />
                <img
                  v-if="schoolLogoPreviewUrl && !logoPreviewFailed"
                  :src="schoolLogoPreviewUrl"
                  alt="School logo preview"
                  class="mx-auto size-24 rounded-xl border border-slate-200 object-contain p-2 shadow-sm dark:border-slate-700"
                  @error="logoPreviewFailed = true"
                />
                <ImagePlus
                  v-else
                  :size="24"
                  aria-hidden="true"
                  class="mx-auto text-brand-600 dark:text-brand-400"
                />
                <p class="mt-2 text-sm font-semibold text-slate-900 dark:text-white">
                  {{
                    schoolLogoPreviewUrl && !logoPreviewFailed
                      ? 'Click to replace or drag and drop'
                      : 'Click to choose or drag and drop'
                  }}
                </p>
                <p id="school-logo-help" class="mt-1 text-xs text-slate-500 dark:text-slate-400">
                  PNG, JPEG, or WebP up to 2 MB.
                </p>
                <p
                  v-if="logoFile"
                  class="mt-2 truncate text-xs text-slate-600 dark:text-slate-300"
                  aria-live="polite"
                >
                  Selected: {{ logoFile.name }}
                </p>
              </div>
              <label
                v-if="profileQuery.data.value.logo_asset_uuid"
                class="mt-3 flex items-center gap-2 text-sm text-slate-700 dark:text-slate-300"
              >
                <input
                  v-model="removeLogo"
                  type="checkbox"
                  class="size-4 rounded border-slate-300 text-brand-700"
                />
                Remove the current logo
              </label>
              <p v-if="logoFile" class="mt-2 text-xs text-slate-600 dark:text-slate-300">
                Selected: {{ logoFile.name }}
              </p>
            </div>
          </div>
        </div>

        <div class="border-t border-slate-200 pt-6 dark:border-slate-800">
          <h3 class="text-sm font-semibold text-slate-950 dark:text-white">Location</h3>
          <div class="mt-4 grid gap-4 sm:grid-cols-2">
            <label
              ><span class="form-label">Region</span
              ><input
                v-model="region"
                class="form-input"
                :aria-invalid="Boolean(errors.region)"
              /><span v-if="errors.region" class="form-error">{{ errors.region }}</span></label
            >
            <label
              ><span class="form-label">Schools division</span
              ><input
                v-model="schoolsDivision"
                class="form-input"
                :aria-invalid="Boolean(errors.schools_division)"
              /><span v-if="errors.schools_division" class="form-error">{{
                errors.schools_division
              }}</span></label
            >
            <label
              ><span class="form-label">District</span
              ><input
                v-model="district"
                class="form-input"
                :aria-invalid="Boolean(errors.district)"
              /><span v-if="errors.district" class="form-error">{{ errors.district }}</span></label
            >
            <label
              ><span class="form-label">Timezone</span
              ><select
                v-model="timezone"
                class="form-input"
                :aria-invalid="Boolean(errors.timezone)"
              >
                <option value="Asia/Manila">Asia/Manila</option></select
              ><span v-if="errors.timezone" class="form-error">{{ errors.timezone }}</span></label
            >
          </div>
          <label class="mt-4 block"
            ><span class="form-label">Address</span
            ><textarea
              v-model="address"
              rows="3"
              class="form-input resize-none"
              :aria-invalid="Boolean(errors.address)"
            /><span v-if="errors.address" class="form-error">{{ errors.address }}</span></label
          >
        </div>

        <div class="border-t border-slate-200 pt-6 dark:border-slate-800">
          <h3 class="text-sm font-semibold text-slate-950 dark:text-white">
            Leadership and contact
          </h3>
          <div class="mt-4 space-y-4">
            <label class="block"
              ><span class="form-label">School head</span
              ><input
                v-model="schoolHeadName"
                class="form-input"
                :aria-invalid="Boolean(errors.school_head_name)"
              /><span v-if="errors.school_head_name" class="form-error">{{
                errors.school_head_name
              }}</span></label
            >
            <div class="grid gap-4 sm:grid-cols-2">
              <label
                ><span class="form-label">Contact email</span
                ><input
                  v-model="contactEmail"
                  type="email"
                  class="form-input"
                  :aria-invalid="Boolean(errors.contact_email)"
                /><span v-if="errors.contact_email" class="form-error">{{
                  errors.contact_email
                }}</span></label
              >
              <label
                ><span class="form-label">Contact phone</span
                ><input
                  v-model="contactPhone"
                  class="form-input"
                  :aria-invalid="Boolean(errors.contact_phone)"
                /><span v-if="errors.contact_phone" class="form-error">{{
                  errors.contact_phone
                }}</span></label
              >
            </div>
          </div>
        </div>

        <fieldset class="border-t border-slate-200 pt-6 dark:border-slate-800">
          <legend class="text-sm font-normal text-slate-950 dark:text-white">
            Supported grade levels
          </legend>
          <div class="mt-4 grid grid-cols-3 gap-3">
            <label
              v-for="grade in [7, 8, 9, 10, 11, 12]"
              :key="grade"
              class="form-control-frame flex items-center gap-2 rounded-lg border px-3 py-2.5 text-sm font-normal"
              :aria-invalid="Boolean(errors.supported_grade_levels)"
              :class="{ 'border-red-500': errors.supported_grade_levels }"
              ><input
                v-model="supportedGradeLevels"
                type="checkbox"
                :value="grade"
                class="size-4 rounded border-slate-300 text-brand-700"
              />
              Grade {{ grade }}</label
            >
          </div>
          <span v-if="errors.supported_grade_levels" class="form-error">{{
            errors.supported_grade_levels
          }}</span>
        </fieldset>
      </form>

      <template #footer>
        <div class="form-drawer-actions">
          <BaseButton variant="secondary" :disabled="isSubmitting" @click="closeDrawer"
            >Cancel</BaseButton
          >
          <BaseButton type="submit" form="school-profile-form" :disabled="isSubmitting">{{
            isSubmitting ? 'Updating…' : 'Update'
          }}</BaseButton>
        </div>
      </template>
    </FormDrawer>
  </section>
</template>
