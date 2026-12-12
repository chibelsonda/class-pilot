import type {
  BackendScheduleEntry,
  BackendScheduleVersion,
} from '@/features/scheduler/schemas/backendSchedules';

export interface TeacherApiRow {
  uuid: string;
  school_uuid: string;
  department_uuid: string | null;
  employee_number: string | null;
  first_name: string;
  middle_name: string | null;
  last_name: string;
  email: string | null;
  photo_path?: string | null;
  max_daily_minutes?: number;
  max_weekly_minutes?: number;
  is_active: boolean;
  created_at?: string;
  updated_at?: string;
}

export interface TeacherSpecializationOptionApiRow {
  subject_uuid: string;
  subject_code: string;
  subject_name: string;
  department_name: string | null;
  is_selected: boolean;
}

export type OptimizationPreset =
  | 'balanced'
  | 'teacher_friendly'
  | 'section_friendly'
  | 'room_efficient'
  | 'minimal_changes'
  | 'custom';

export interface SchedulingPolicyProfileApiRow {
  uuid: string;
  name: string;
  optimization_preset: OptimizationPreset;
  max_consecutive_periods: number;
  minimize_teacher_gaps_weight: number;
  minimize_section_gaps_weight: number;
  distribute_subjects_weight: number;
  minimize_room_transfers_weight: number;
  preferred_periods_weight: number;
  reduce_consecutive_weight: number;
  designated_rooms_weight: number;
  balance_early_late_weight: number;
  preserve_existing_weight: number;
  is_term_active: boolean;
  updated_at: string;
}

export interface SchoolContextApiRow {
  school_uuid: string;
  membership_uuid: string;
  name: string;
  school_code: string | null;
  timezone: string;
  role_codes: string[];
  school_year_uuid: string | null;
  school_year_name: string | null;
  academic_term_uuid: string | null;
  academic_term_name: string | null;
}

export interface InvitationApiRow {
  invitation_uuid: string;
  email: string;
  role_code: string;
  status: string;
  expires_at: string;
  created_at: string;
  delivery_status: 'not_requested' | 'pending' | 'sent' | 'failed';
  delivery_attempts: number;
  last_delivery_at: string | null;
  delivered_at: string | null;
  last_delivery_error: string | null;
}

export interface DepartmentApiRow {
  uuid: string;
  school_uuid: string;
  name: string;
  code: string | null;
  is_active: boolean;
}

export interface SubjectApiRow {
  uuid: string;
  school_uuid: string;
  department_uuid: string | null;
  code: string;
  name: string;
  required_room_type: string | null;
  color: string;
  is_active: boolean;
}

export interface SectionApiRow {
  uuid: string;
  school_uuid: string;
  school_year_uuid: string;
  code: string;
  name: string;
  grade_level: number;
  grade_level_uuid: string;
  student_count: number;
  is_active: boolean;
}

export interface RoomApiRow {
  uuid: string;
  school_uuid: string;
  code: string;
  name: string;
  room_type: string;
  capacity: number;
  is_active: boolean;
}

export interface DashboardSummaryApiRow {
  school_uuid: string;
  teacher_count: number;
  department_count: number;
  subject_count: number;
  section_count: number;
  room_count: number;
  assignment_count: number;
  schedule_version_count: number;
  published_schedule_count: number;
}

export interface SchoolYearApiRow {
  uuid: string;
  school_uuid: string;
  name: string;
  starts_on: string;
  ends_on: string;
  is_active: boolean;
  archived_at: string | null;
}

export interface AcademicTermApiRow {
  uuid: string;
  school_uuid: string;
  school_year_uuid: string;
  name: string;
  sequence: number;
  starts_on: string;
  ends_on: string;
  is_active: boolean;
  archived_at: string | null;
}

export interface GradeLevelApiRow {
  uuid: string;
  school_uuid: string;
  grade_number: number;
  label: string;
  stage: 'junior_high' | 'senior_high';
  is_active: boolean;
  archived_at: string | null;
}

export interface CurriculumApiRow {
  curriculum_uuid: string;
  school_uuid: string;
  name: string;
  description: string | null;
  curriculum_is_active: boolean;
  archived_at: string | null;
  version_uuid: string;
  version_label: string;
  effective_from: string | null;
  effective_to: string | null;
  verification_status: 'sample' | 'unverified' | 'pending_review' | 'verified';
  policy_reference: string | null;
  version_is_active: boolean;
  requirement_count: number;
}

export interface CurriculumRequirementApiRow {
  uuid: string;
  school_uuid: string;
  version_uuid: string;
  subject_uuid: string;
  subject_code: string;
  subject_name: string;
  grade_level_uuid: string;
  grade_number: number;
  required_instructional_minutes: number;
  meetings_per_week: number;
  meeting_duration_minutes: number;
  consecutive_periods: number;
  required_room_type: string | null;
}

export interface LearningGroupApiRow {
  uuid: string;
  school_uuid: string;
  school_year_uuid: string;
  academic_term_uuid: string | null;
  name: string;
  code: string;
  group_type: 'elective' | 'subgroup' | 'cross_section' | 'combined';
  is_active: boolean;
  section_uuids: string[];
  section_names: string[];
}

export interface ScheduleShiftApiRow {
  uuid: string;
  school_uuid: string;
  academic_term_uuid: string;
  name: string;
  code: string;
  starts_at_minute: number;
  ends_at_minute: number;
  is_active: boolean;
  section_uuids: string[];
  section_names: string[];
  time_slot_count: number;
}

export interface ScheduleTimeSlotApiRow {
  uuid: string;
  school_uuid: string;
  shift_uuid: string;
  day_of_week: number;
  sequence: number;
  label: string;
  starts_at_minute: number;
  ends_at_minute: number;
  slot_type: 'instructional' | 'break' | 'reserved';
  is_active: boolean;
}

export interface TeacherAvailabilityApiRow {
  uuid: string;
  school_uuid: string;
  academic_term_uuid: string;
  teacher_uuid: string;
  teacher_name: string;
  day_of_week: number;
  starts_at_minute: number;
  ends_at_minute: number;
  availability_type: 'available' | 'unavailable' | 'preferred';
  note: string | null;
}

export interface TeachingAssignmentApiRow {
  uuid: string;
  school_uuid: string;
  academic_term_uuid: string;
  teacher_uuid: string;
  teacher_name: string;
  subject_uuid: string;
  subject_code: string;
  subject_name: string;
  target_type: 'section' | 'learning_group';
  target_uuid: string;
  target_name: string;
  meetings_per_week: number;
  meeting_duration_minutes: number;
  required_instructional_minutes: number | null;
  consecutive_periods: number;
  required_room_type: string | null;
  preferred_room_uuid: string | null;
  preferred_room_name: string | null;
  is_locked: boolean;
}

export interface SchedulingReadinessApiRow {
  code: string;
  severity: 'error' | 'warning';
  entity_type: string;
  entity_uuid: string;
  message: string;
}

export interface TeacherLoadPolicyApiRow {
  policy_uuid: string;
  code: string;
  title: string;
  policy_applies: boolean;
  ordinary_daily_minutes: number;
  ordinary_weekly_minutes: number;
  overload_daily_ceiling_minutes: number;
  overload_weekly_ceiling_minutes: number;
  workday_minutes: number;
  class_advising_daily_minutes: number;
  source_reference: string;
  source_url: string;
  implementation_source_url: string;
  reviewed_on: string;
  effective_from: string;
}

export type ScheduleEntryApiRow = BackendScheduleEntry;
export type ScheduleVersionApiRow = BackendScheduleVersion;

export interface TeacherAccountLinkOptionApiRow {
  membership_uuid: string;
  display_name: string;
  email: string;
  is_linked_to_teacher: boolean;
  linked_teacher_uuid: string | null;
  linked_teacher_name: string | null;
}

export interface TeacherPortalContextApiRow {
  teacher_uuid: string;
  teacher_name: string;
  employee_number: string | null;
  department_name: string | null;
  max_daily_minutes: number;
  max_weekly_minutes: number;
  academic_term_uuid: string | null;
  academic_term_name: string | null;
  schedule_version_uuid: string | null;
  version_number: number | null;
  published_at: string | null;
  weekly_minutes: number;
  subject_count: number;
  target_count: number;
}

export interface TeacherPortalScheduleEntryApiRow {
  entry_uuid: string;
  assignment_uuid: string;
  meeting_index: number;
  subject_uuid: string;
  subject_code: string;
  subject_name: string;
  target_uuid: string;
  target_name: string;
  room_uuid: string;
  room_name: string;
  time_slot_uuid: string;
  day_of_week: number;
  starts_at_minute: number;
  ends_at_minute: number;
}

export interface TeacherPortalAvailabilityApiRow {
  availability_uuid: string;
  day_of_week: number;
  starts_at_minute: number;
  ends_at_minute: number;
  availability_type: 'available' | 'unavailable' | 'preferred';
  note: string | null;
}

export interface TeacherAbsenceApiRow {
  absence_uuid: string;
  academic_term_uuid: string;
  absence_date: string;
  category: 'sick' | 'personal' | 'official_business' | 'emergency' | 'other';
  reason: string;
  status: 'pending' | 'approved' | 'rejected' | 'cancelled';
  review_note: string | null;
  created_at: string;
  reviewed_at: string | null;
}

export interface ManagedTeacherAbsenceApiRow extends TeacherAbsenceApiRow {
  teacher_uuid: string;
  teacher_name: string;
  academic_term_name: string;
}

export interface PublishedEntryForDateApiRow {
  entry_uuid: string;
  teacher_uuid: string;
  teacher_name: string;
  subject_uuid: string;
  subject_code: string;
  subject_name: string;
  target_uuid: string;
  target_name: string;
  room_uuid: string;
  room_name: string;
  starts_at_minute: number;
  ends_at_minute: number;
  approved_absence_uuid: string | null;
  open_exception_uuid: string | null;
  open_exception_status: string | null;
}

export interface SubstituteRecommendationApiRow {
  teacher_uuid: string;
  teacher_name: string;
  department_name: string | null;
  projected_daily_minutes: number;
  max_daily_minutes: number;
  recommendation_score: number;
}

export interface ScheduleExceptionApiRow {
  exception_uuid: string;
  occurrence_date: string;
  exception_type: 'substitution' | 'room_change' | 'cancellation';
  status: 'pending' | 'approved' | 'rejected' | 'cancelled';
  subject_name: string;
  target_name: string;
  starts_at_minute: number;
  ends_at_minute: number;
  original_teacher_name: string;
  substitute_teacher_name: string | null;
  original_room_name: string;
  replacement_room_name: string | null;
  reason: string;
  review_note: string | null;
  created_at: string;
  reviewed_at: string | null;
}

export interface EffectiveDailyScheduleApiRow {
  entry_uuid: string;
  exception_uuid: string | null;
  assignment_status: 'regular' | 'substituted_out' | 'substitution' | 'room_changed' | 'cancelled';
  subject_code: string;
  subject_name: string;
  target_name: string;
  original_teacher_name: string;
  effective_teacher_name: string | null;
  room_name: string;
  starts_at_minute: number;
  ends_at_minute: number;
}

export interface ScheduleWorkflowResultApiRow {
  version_uuid: string;
  status: ScheduleVersionApiRow['status'];
  revision: number;
  published_at: string | null;
}

export interface ScheduleReviewApiRow {
  review_uuid: string;
  action: 'submitted' | 'approved' | 'changes_requested' | 'published';
  comment: string | null;
  reviewer_display_name: string;
  created_at: string;
}

export type NotificationEventType =
  | 'schedule_submitted'
  | 'schedule_approved'
  | 'schedule_changes_requested'
  | 'schedule_published'
  | 'substitution_assigned'
  | 'substitution_cancelled';

export interface NotificationApiRow {
  notification_uuid: string;
  event_type: NotificationEventType;
  title: string;
  body: string;
  schedule_version_uuid: string;
  read_at: string | null;
  created_at: string;
}

export interface NotificationCenterApiRow {
  unread_count: number;
  notifications: NotificationApiRow[];
}

export interface NotificationPreferencesApiRow {
  schedule_submitted: boolean;
  schedule_approved: boolean;
  schedule_changes_requested: boolean;
  schedule_published: boolean;
  email_enabled: boolean;
}

export interface SchoolProfileApiRow {
  school_uuid: string;
  name: string;
  school_code: string | null;
  school_type:
    | 'public_secondary'
    | 'public_integrated'
    | 'science_high_school'
    | 'private'
    | 'laboratory'
    | 'other';
  region: string | null;
  schools_division: string | null;
  district: string | null;
  address: string | null;
  school_head_name: string | null;
  contact_email: string | null;
  contact_phone: string | null;
  logo_path: string | null;
  supported_grade_levels: number[];
  timezone: string;
  status: 'active' | 'inactive' | 'suspended' | 'archived';
  can_manage: boolean;
}

export interface ImportJobApiRow {
  uuid: string;
  resource_type: 'departments' | 'subjects' | 'sections' | 'rooms' | 'teachers';
  file_name: string;
  status: 'processing' | 'completed' | 'failed';
  row_count: number;
  imported_count: number;
  error_count: number;
  created_at: string;
  completed_at: string | null;
}

export interface ImportErrorApiRow {
  row_number: number;
  field_name: string | null;
  message: string;
  row_data: Record<string, unknown>;
}

export interface SubscriptionEntitlementApiValue {
  enabled: boolean;
  limit: number | null;
}

export interface SubscriptionPlanApiRow {
  plan_uuid: string;
  code: string;
  name: string;
  description: string | null;
  currency: string;
  monthly_price_minor: number | null;
  annual_price_minor: number | null;
  trial_days: number;
  entitlements: Record<string, SubscriptionEntitlementApiValue>;
}

export interface SchoolSubscriptionApiRow {
  school_uuid: string;
  subscription_uuid: string;
  plan_uuid: string;
  plan_code: string;
  plan_name: string;
  status: 'trialing' | 'active' | 'grace_period' | 'expired' | 'canceled';
  billing_interval: 'monthly' | 'annual';
  starts_at: string;
  trial_ends_at: string | null;
  current_period_ends_at: string | null;
  grace_ends_at: string | null;
  currency: string;
  price_minor: number | null;
  is_writable: boolean;
  entitlements: Record<string, SubscriptionEntitlementApiValue>;
  usage: {
    teachers: number;
    sections: number;
    users: number;
    schedule_versions: number;
  };
}

export interface BillingRequestApiRow {
  request_uuid: string;
  plan_uuid: string;
  plan_name: string;
  requested_interval: 'monthly' | 'annual';
  status: 'pending' | 'approved' | 'rejected' | 'canceled';
  notes: string | null;
  review_notes: string | null;
  created_at: string;
  reviewed_at: string | null;
}

export interface ScheduleEntryEditOptionsApiRow {
  time_slots: Array<{
    uuid: string;
    day_of_week: number;
    starts_at_minute: number;
    ends_at_minute: number;
    label: string;
  }>;
  rooms: Array<{
    uuid: string;
    name: string;
    code: string;
    room_type: string;
    capacity: number;
  }>;
}

export interface ScheduleEditHistoryApiRow {
  can_undo: boolean;
  can_redo: boolean;
  operations: Array<{
    operation_uuid: string;
    operation_type: 'move' | 'swap';
    entry_count: number;
    is_applied: boolean;
    is_superseded: boolean;
    actor_display_name: string;
    created_at: string;
  }>;
}
