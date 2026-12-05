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

export interface ScheduleVersionApiRow {
  version_uuid: string;
  version_number: number;
  status: 'draft' | 'under_review' | 'changes_requested' | 'approved' | 'published' | 'archived';
  revision: number;
  seed: number | null;
  entry_count: number;
  created_at: string;
  published_at: string | null;
}

export interface ScheduleEntryApiRow {
  entry_uuid: string;
  assignment_uuid: string;
  meeting_index: number;
  teacher_uuid: string;
  teacher_name: string;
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
  is_locked: boolean;
}

export type ScheduleGenerationJobStatus =
  | 'queued'
  | 'leased'
  | 'result_ready'
  | 'completed'
  | 'infeasible'
  | 'timed_out'
  | 'cancelled'
  | 'failed';

export interface ScheduleGenerationJobApiRow {
  job_uuid: string;
  status: ScheduleGenerationJobStatus;
  solver_kind: 'ortools_cp_sat';
  seed: number;
  time_limit_ms: number;
  regeneration_scope: 'full' | 'teacher' | 'section';
  baseline_schedule_version_uuid: string | null;
  scope_resource_uuid: string | null;
  attempt_count: number;
  failure_code: string | null;
  schedule_version_uuid: string | null;
  result_metrics: {
    elapsed_ms?: number;
    explored_nodes?: number;
    objective_value?: number;
  };
  cancel_requested_at: string | null;
  started_at: string | null;
  completed_at: string | null;
  requested_at: string;
}

export interface ScheduleGenerationPreviewApiRow {
  job_uuid: string;
  assignment_uuid: string;
  meeting_index: number;
  teacher_uuid: string;
  teacher_name: string;
  subject_uuid: string;
  subject_code: string;
  subject_name: string;
  target_type: 'section' | 'learning_group';
  target_uuid: string;
  target_name: string;
  room_uuid: string;
  room_name: string;
  time_slot_uuid: string;
  day_of_week: number;
  starts_at_minute: number;
  ends_at_minute: number;
  is_locked: boolean;
  total_count: number;
}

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

export interface Database {
  api: {
    Tables: Record<never, never>;
    Views: {
      teachers: {
        Row: Required<TeacherApiRow>;
        Relationships: [];
      };
    };
    Functions: {
      create_teacher: {
        Args: {
          p_school_uuid: string;
          p_department_uuid: string | null;
          p_employee_number: string | null;
          p_first_name: string;
          p_middle_name: string | null;
          p_last_name: string;
          p_email: string | null;
        };
        Returns: TeacherApiRow[];
      };
      update_teacher: {
        Args: {
          p_school_uuid: string;
          p_teacher_uuid: string;
          p_department_uuid: string | null;
          p_employee_number: string | null;
          p_first_name: string;
          p_middle_name: string | null;
          p_last_name: string;
          p_email: string | null;
        };
        Returns: TeacherApiRow[];
      };
      list_teachers: {
        Args: {
          p_school_uuid: string;
          p_search?: string | null;
          p_page?: number;
          p_page_size?: number;
        };
        Returns: (TeacherApiRow & { total_count: number })[];
      };
      list_teacher_directory: {
        Args: {
          p_school_uuid: string;
          p_search?: string | null;
          p_page?: number;
          p_page_size?: number;
        };
        Returns: (TeacherApiRow & { photo_path: string | null; total_count: number })[];
      };
      save_teacher_photo: {
        Args: {
          p_school_uuid: string;
          p_teacher_uuid: string;
          p_photo_path: string | null;
        };
        Returns: { uuid: string; photo_path: string | null }[];
      };
      archive_teacher: {
        Args: { p_school_uuid: string; p_teacher_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_departments: {
        Args: { p_school_uuid: string };
        Returns: {
          uuid: string;
          school_uuid: string;
          name: string;
          code: string | null;
          is_active: boolean;
        }[];
      };
      list_departments_page: {
        Args: {
          p_school_uuid: string;
          p_search?: string | null;
          p_page?: number;
          p_page_size?: number;
        };
        Returns: (DepartmentApiRow & { total_count: number })[];
      };
      save_department: {
        Args: {
          p_school_uuid: string;
          p_name: string;
          p_code: string | null;
          p_department_uuid: string | null;
        };
        Returns: DepartmentApiRow[];
      };
      archive_department: {
        Args: { p_school_uuid: string; p_department_uuid: string };
        Returns: { uuid: string; is_active: boolean }[];
      };
      list_teacher_specialization_options: {
        Args: { p_school_uuid: string; p_teacher_uuid: string };
        Returns: TeacherSpecializationOptionApiRow[];
      };
      save_teacher_specializations: {
        Args: { p_school_uuid: string; p_teacher_uuid: string; p_subject_uuids: string[] };
        Returns: { teacher_uuid: string; subject_count: number }[];
      };
      list_subjects: {
        Args: {
          p_school_uuid: string;
          p_search?: string | null;
          p_page?: number;
          p_page_size?: number;
        };
        Returns: (SubjectApiRow & { total_count: number })[];
      };
      save_subject: {
        Args: {
          p_school_uuid: string;
          p_department_uuid: string | null;
          p_code: string;
          p_name: string;
          p_required_room_type: string | null;
          p_color: string;
          p_subject_uuid: string | null;
        };
        Returns: SubjectApiRow[];
      };
      archive_subject: {
        Args: { p_school_uuid: string; p_subject_uuid: string };
        Returns: { uuid: string; is_active: boolean }[];
      };
      list_sections: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string;
          p_search?: string | null;
          p_page?: number;
          p_page_size?: number;
        };
        Returns: (SectionApiRow & { total_count: number })[];
      };
      save_section: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string;
          p_name: string;
          p_code: string | null;
          p_grade_level: number;
          p_student_count: number;
          p_section_uuid: string | null;
        };
        Returns: SectionApiRow[];
      };
      archive_section: {
        Args: { p_school_uuid: string; p_section_uuid: string };
        Returns: { uuid: string; is_active: boolean }[];
      };
      list_rooms: {
        Args: {
          p_school_uuid: string;
          p_search?: string | null;
          p_page?: number;
          p_page_size?: number;
        };
        Returns: (RoomApiRow & { total_count: number })[];
      };
      save_room: {
        Args: {
          p_school_uuid: string;
          p_code: string;
          p_name: string;
          p_room_type: string;
          p_capacity: number;
          p_room_uuid: string | null;
        };
        Returns: RoomApiRow[];
      };
      archive_room: {
        Args: { p_school_uuid: string; p_room_uuid: string };
        Returns: { uuid: string; is_active: boolean }[];
      };
      get_dashboard_summary: {
        Args: { p_school_uuid: string };
        Returns: DashboardSummaryApiRow[];
      };
      list_school_years: {
        Args: { p_school_uuid: string; p_include_archived?: boolean };
        Returns: SchoolYearApiRow[];
      };
      save_school_year: {
        Args: {
          p_school_uuid: string;
          p_name: string;
          p_starts_on: string;
          p_ends_on: string;
          p_is_active: boolean;
          p_school_year_uuid: string | null;
        };
        Returns: SchoolYearApiRow[];
      };
      archive_school_year: {
        Args: { p_school_uuid: string; p_school_year_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_academic_terms: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string;
          p_include_archived?: boolean;
        };
        Returns: AcademicTermApiRow[];
      };
      save_academic_term: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string;
          p_name: string;
          p_sequence: number;
          p_starts_on: string;
          p_ends_on: string;
          p_is_active: boolean;
          p_academic_term_uuid: string | null;
        };
        Returns: AcademicTermApiRow[];
      };
      archive_academic_term: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      apply_deped_calendar_setup: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string;
          p_term_1_ends_on: string;
          p_term_2_ends_on: string;
        };
        Returns: {
          school_year_uuid: string;
          school_year_starts_on: string;
          school_year_ends_on: string;
          academic_term_count: number;
        }[];
      };
      list_grade_levels: {
        Args: { p_school_uuid: string; p_include_archived?: boolean };
        Returns: GradeLevelApiRow[];
      };
      save_grade_level: {
        Args: {
          p_school_uuid: string;
          p_grade_number: number;
          p_label: string;
          p_stage: string;
          p_grade_level_uuid: string | null;
        };
        Returns: GradeLevelApiRow[];
      };
      archive_grade_level: {
        Args: { p_school_uuid: string; p_grade_level_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_curricula: {
        Args: { p_school_uuid: string; p_include_archived?: boolean };
        Returns: CurriculumApiRow[];
      };
      save_curriculum: {
        Args: {
          p_school_uuid: string;
          p_name: string;
          p_description: string;
          p_version_label: string;
          p_effective_from: string | null;
          p_effective_to: string | null;
          p_verification_status: string;
          p_policy_reference: string;
          p_version_is_active: boolean;
          p_curriculum_uuid: string | null;
          p_version_uuid: string | null;
        };
        Returns: CurriculumApiRow[];
      };
      archive_curriculum: {
        Args: { p_school_uuid: string; p_curriculum_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_curriculum_requirements: {
        Args: { p_school_uuid: string; p_version_uuid: string };
        Returns: CurriculumRequirementApiRow[];
      };
      save_curriculum_requirement: {
        Args: {
          p_school_uuid: string;
          p_version_uuid: string;
          p_subject_uuid: string;
          p_grade_level_uuid: string;
          p_required_instructional_minutes: number;
          p_meetings_per_week: number;
          p_meeting_duration_minutes: number;
          p_consecutive_periods: number;
          p_required_room_type: string;
          p_requirement_uuid: string | null;
        };
        Returns: { uuid: string }[];
      };
      archive_curriculum_requirement: {
        Args: { p_school_uuid: string; p_requirement_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_learning_groups: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string;
          p_academic_term_uuid: string | null;
        };
        Returns: LearningGroupApiRow[];
      };
      save_learning_group: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string;
          p_academic_term_uuid: string | null;
          p_name: string;
          p_code: string;
          p_group_type: string;
          p_section_uuids: string[];
          p_learning_group_uuid: string | null;
        };
        Returns: { uuid: string }[];
      };
      archive_learning_group: {
        Args: { p_school_uuid: string; p_learning_group_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_schedule_shifts: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: ScheduleShiftApiRow[];
      };
      save_schedule_shift: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_name: string;
          p_code: string;
          p_starts_at_minute: number;
          p_ends_at_minute: number;
          p_section_uuids: string[];
          p_shift_uuid: string | null;
        };
        Returns: { uuid: string }[];
      };
      archive_schedule_shift: {
        Args: { p_school_uuid: string; p_shift_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_schedule_time_slots: {
        Args: { p_school_uuid: string; p_shift_uuid: string };
        Returns: ScheduleTimeSlotApiRow[];
      };
      save_schedule_time_slot: {
        Args: {
          p_school_uuid: string;
          p_shift_uuid: string;
          p_day_of_week: number;
          p_sequence: number;
          p_label: string;
          p_starts_at_minute: number;
          p_ends_at_minute: number;
          p_slot_type: string;
          p_time_slot_uuid: string | null;
        };
        Returns: { uuid: string }[];
      };
      archive_schedule_time_slot: {
        Args: { p_school_uuid: string; p_time_slot_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_teacher_availability: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_teacher_uuid: string | null;
        };
        Returns: TeacherAvailabilityApiRow[];
      };
      save_teacher_availability: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_teacher_uuid: string;
          p_day_of_week: number;
          p_starts_at_minute: number;
          p_ends_at_minute: number;
          p_availability_type: string;
          p_note: string;
          p_availability_uuid: string | null;
        };
        Returns: { uuid: string }[];
      };
      archive_teacher_availability: {
        Args: { p_school_uuid: string; p_availability_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      list_teaching_assignments: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: TeachingAssignmentApiRow[];
      };
      save_teaching_assignment: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_teacher_uuid: string;
          p_subject_uuid: string;
          p_target_type: string;
          p_target_uuid: string;
          p_meetings_per_week: number;
          p_meeting_duration_minutes: number;
          p_required_instructional_minutes: number;
          p_consecutive_periods: number;
          p_required_room_type: string;
          p_preferred_room_uuid: string | null;
          p_is_locked: boolean;
          p_assignment_uuid: string | null;
        };
        Returns: { uuid: string }[];
      };
      archive_teaching_assignment: {
        Args: { p_school_uuid: string; p_assignment_uuid: string };
        Returns: { uuid: string; archived_at: string }[];
      };
      save_teacher_load_limits: {
        Args: {
          p_school_uuid: string;
          p_teacher_uuid: string;
          p_max_daily_minutes: number;
          p_max_weekly_minutes: number;
          p_overload_authorization_reference: string;
        };
        Returns: {
          teacher_uuid: string;
          max_daily_minutes: number;
          max_weekly_minutes: number;
          overload_authorization_reference: string | null;
          policy_uuid: string | null;
          policy_applies: boolean;
        }[];
      };
      get_teacher_load_policy: {
        Args: { p_school_uuid: string };
        Returns: TeacherLoadPolicyApiRow[];
      };
      get_scheduling_readiness: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: SchedulingReadinessApiRow[];
      };
      list_scheduling_policy_profiles: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: SchedulingPolicyProfileApiRow[];
      };
      save_scheduling_policy_profile: {
        Args: {
          p_school_uuid: string;
          p_name: string;
          p_optimization_preset: string;
          p_max_consecutive_periods: number;
          p_minimize_teacher_gaps_weight: number;
          p_minimize_section_gaps_weight: number;
          p_distribute_subjects_weight: number;
          p_minimize_room_transfers_weight: number;
          p_preferred_periods_weight: number;
          p_reduce_consecutive_weight: number;
          p_designated_rooms_weight: number;
          p_balance_early_late_weight: number;
          p_preserve_existing_weight: number;
          p_policy_profile_uuid: string | null;
        };
        Returns: string;
      };
      assign_scheduling_policy_profile: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_policy_profile_uuid: string;
        };
        Returns: undefined;
      };
      archive_scheduling_policy_profile: {
        Args: { p_school_uuid: string; p_policy_profile_uuid: string };
        Returns: undefined;
      };
      get_scheduling_problem: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_seed?: number;
          p_time_limit_ms?: number;
        };
        Returns: unknown;
      };
      save_generated_schedule: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_expected_meeting_count: number;
          p_entries: unknown;
          p_seed: number;
          p_generation_metadata?: Record<string, unknown>;
        };
        Returns: Pick<
          ScheduleVersionApiRow,
          'version_uuid' | 'version_number' | 'status' | 'revision' | 'entry_count'
        >[];
      };
      list_schedule_versions: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: ScheduleVersionApiRow[];
      };
      get_schedule_entries: {
        Args: { p_school_uuid: string; p_schedule_version_uuid: string };
        Returns: ScheduleEntryApiRow[];
      };
      enqueue_schedule_generation_job: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_idempotency_key: string;
          p_seed?: number;
          p_time_limit_ms?: number;
          p_baseline_schedule_version_uuid?: string | null;
          p_regeneration_scope?: 'full' | 'teacher' | 'section';
          p_scope_resource_uuid?: string | null;
        };
        Returns: {
          job_uuid: string;
          status: ScheduleGenerationJobStatus;
          solver_kind: 'ortools_cp_sat';
          requested_at: string;
        }[];
      };
      list_schedule_generation_jobs: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: ScheduleGenerationJobApiRow[];
      };
      cancel_schedule_generation_job: {
        Args: { p_school_uuid: string; p_job_uuid: string };
        Returns: {
          job_uuid: string;
          status: ScheduleGenerationJobStatus;
          cancel_requested_at: string;
        }[];
      };
      finalize_schedule_generation_job: {
        Args: { p_school_uuid: string; p_job_uuid: string };
        Returns: {
          job_uuid: string;
          status: 'completed';
          schedule_version_uuid: string;
          version_number: number;
        }[];
      };
      get_schedule_generation_job_preview: {
        Args: {
          p_school_uuid: string;
          p_job_uuid: string;
          p_page?: number;
          p_page_size?: number;
        };
        Returns: ScheduleGenerationPreviewApiRow[];
      };
      update_schedule_entry: {
        Args: {
          p_school_uuid: string;
          p_schedule_version_uuid: string;
          p_expected_revision: number;
          p_entry_uuid: string;
          p_time_slot_uuid: string;
          p_room_uuid: string;
        };
        Returns: { entry_uuid: string; revision: number }[];
      };
      move_schedule_entry: {
        Args: {
          p_school_uuid: string;
          p_schedule_version_uuid: string;
          p_expected_revision: number;
          p_entry_uuid: string;
          p_time_slot_uuid: string;
          p_room_uuid: string;
        };
        Returns: { entry_uuid: string; revision: number; operation_uuid: string }[];
      };
      swap_schedule_entries: {
        Args: {
          p_school_uuid: string;
          p_schedule_version_uuid: string;
          p_expected_revision: number;
          p_first_entry_uuid: string;
          p_second_entry_uuid: string;
        };
        Returns: {
          first_entry_uuid: string;
          second_entry_uuid: string;
          revision: number;
          operation_uuid: string;
        }[];
      };
      restore_schedule_edit: {
        Args: {
          p_school_uuid: string;
          p_schedule_version_uuid: string;
          p_expected_revision: number;
          p_direction: 'undo' | 'redo';
        };
        Returns: {
          operation_uuid: string;
          operation_type: 'move' | 'swap';
          revision: number;
          direction: 'undo' | 'redo';
        }[];
      };
      get_schedule_edit_history: {
        Args: { p_school_uuid: string; p_schedule_version_uuid: string };
        Returns: ScheduleEditHistoryApiRow;
      };
      transition_schedule_version: {
        Args: {
          p_school_uuid: string;
          p_schedule_version_uuid: string;
          p_expected_revision: number;
          p_action: string;
          p_comment?: string;
        };
        Returns: ScheduleWorkflowResultApiRow[];
      };
      list_schedule_reviews: {
        Args: { p_school_uuid: string; p_schedule_version_uuid: string };
        Returns: ScheduleReviewApiRow[];
      };
      get_schedule_entry_edit_options: {
        Args: {
          p_school_uuid: string;
          p_schedule_version_uuid: string;
          p_entry_uuid: string;
        };
        Returns: unknown;
      };
      get_notification_center: {
        Args: { p_school_uuid: string; p_limit?: number; p_unread_only?: boolean };
        Returns: NotificationCenterApiRow;
      };
      mark_notifications_read: {
        Args: { p_school_uuid: string; p_notification_uuid?: string | null };
        Returns: number;
      };
      get_notification_preferences: {
        Args: { p_school_uuid: string };
        Returns: NotificationPreferencesApiRow[];
      };
      save_notification_preferences: {
        Args: {
          p_school_uuid: string;
          p_schedule_submitted: boolean;
          p_schedule_approved: boolean;
          p_schedule_changes_requested: boolean;
          p_schedule_published: boolean;
          p_email_enabled: boolean;
        };
        Returns: NotificationPreferencesApiRow[];
      };
      list_my_schools: { Args: Record<never, never>; Returns: SchoolContextApiRow[] };
      get_school_profile: {
        Args: { p_school_uuid: string };
        Returns: SchoolProfileApiRow[];
      };
      save_school_profile: {
        Args: {
          p_school_uuid: string;
          p_name: string;
          p_school_code: string | null;
          p_school_type: SchoolProfileApiRow['school_type'];
          p_region: string | null;
          p_schools_division: string | null;
          p_district: string | null;
          p_address: string | null;
          p_school_head_name: string | null;
          p_contact_email: string | null;
          p_contact_phone: string | null;
          p_logo_path: string | null;
          p_supported_grade_levels: number[];
          p_timezone: string;
        };
        Returns: { school_uuid: string }[];
      };
      list_import_jobs: {
        Args: { p_school_uuid: string; p_limit?: number };
        Returns: ImportJobApiRow[];
      };
      get_import_errors: {
        Args: { p_school_uuid: string; p_import_job_uuid: string };
        Returns: ImportErrorApiRow[];
      };
      import_school_data: {
        Args: {
          p_school_uuid: string;
          p_school_year_uuid: string | null;
          p_resource_type: ImportJobApiRow['resource_type'];
          p_file_name: string;
          p_rows: Record<string, string>[];
        };
        Returns: Array<{
          job_uuid: string;
          status: 'completed' | 'failed';
          row_count: number;
          imported_count: number;
          error_count: number;
          errors: ImportErrorApiRow[];
        }>;
      };
      list_subscription_plans: {
        Args: Record<never, never>;
        Returns: SubscriptionPlanApiRow[];
      };
      get_school_subscription: {
        Args: { p_school_uuid: string };
        Returns: SchoolSubscriptionApiRow[];
      };
      list_billing_requests: {
        Args: { p_school_uuid: string };
        Returns: BillingRequestApiRow[];
      };
      request_subscription_change: {
        Args: {
          p_school_uuid: string;
          p_plan_uuid: string;
          p_billing_interval: 'monthly' | 'annual';
          p_notes: string;
        };
        Returns: Array<{ request_uuid: string; status: 'pending' }>;
      };
      cancel_billing_request: {
        Args: { p_school_uuid: string; p_request_uuid: string };
        Returns: Array<{ request_uuid: string; status: 'canceled' }>;
      };
      get_platform_context: {
        Args: Record<never, never>;
        Returns: Array<{ administrator_uuid: string; is_platform_administrator: true }>;
      };
      get_platform_overview: {
        Args: Record<never, never>;
        Returns: Array<{
          active_school_count: number;
          suspended_school_count: number;
          trialing_subscription_count: number;
          active_subscription_count: number;
          read_only_subscription_count: number;
          pending_billing_request_count: number;
        }>;
      };
      list_platform_schools: {
        Args: { p_search?: string; p_page?: number; p_page_size?: number };
        Returns: Array<{
          school_uuid: string;
          name: string;
          school_code: string | null;
          status: string;
          plan_name: string | null;
          subscription_status: string | null;
          access_ends_at: string | null;
          member_count: number;
          teacher_count: number;
          section_count: number;
          total_count: number;
        }>;
      };
      update_platform_school_status: {
        Args: { p_school_uuid: string; p_status: 'active' | 'suspended' };
        Returns: Array<{ school_uuid: string; status: string }>;
      };
      save_subscription_plan: {
        Args: {
          p_plan_uuid: string | null;
          p_code: string;
          p_name: string;
          p_description: string;
          p_currency: string;
          p_monthly_price_minor: number;
          p_annual_price_minor: number;
          p_trial_days: number;
          p_is_active: boolean;
          p_entitlements: Record<string, { enabled: boolean; limit: number | null }>;
        };
        Returns: Array<{ plan_uuid: string; code: string; name: string }>;
      };
      list_platform_subscription_plans: {
        Args: Record<never, never>;
        Returns: Array<
          SubscriptionPlanApiRow & {
            is_active: boolean;
          }
        >;
      };
      list_platform_billing_requests: {
        Args: { p_status?: string; p_limit?: number };
        Returns: Array<{
          request_uuid: string;
          school_uuid: string;
          school_name: string;
          plan_uuid: string;
          plan_name: string;
          requested_interval: string;
          status: string;
          notes: string | null;
          created_at: string;
        }>;
      };
      review_billing_request: {
        Args: {
          p_request_uuid: string;
          p_decision: 'approved' | 'rejected';
          p_period_ends_at: string | null;
          p_grace_days: number;
          p_external_reference: string;
          p_review_notes: string;
        };
        Returns: Array<{
          request_uuid: string;
          status: string;
          subscription_uuid: string | null;
        }>;
      };
      list_platform_curriculum_reviews: {
        Args: { p_status?: string; p_limit?: number };
        Returns: Array<{
          school_uuid: string;
          school_name: string;
          curriculum_uuid: string;
          curriculum_name: string;
          version_uuid: string;
          version_label: string;
          effective_from: string | null;
          effective_to: string | null;
          verification_status: string;
          policy_reference: string | null;
          requirement_count: number;
          review_decision: string | null;
          review_notes: string | null;
          reviewed_at: string | null;
          submitted_at: string;
        }>;
      };
      review_platform_curriculum_version: {
        Args: {
          p_version_uuid: string;
          p_decision: 'approved' | 'rejected';
          p_review_notes: string;
        };
        Returns: Array<{
          version_uuid: string;
          verification_status: string;
          reviewed_at: string;
        }>;
      };
      list_platform_audit_logs: {
        Args: { p_action?: string | null; p_page?: number; p_page_size?: number };
        Returns: Array<{
          audit_uuid: string;
          action: string;
          resource_type: string;
          resource_uuid: string | null;
          school_uuid: string | null;
          school_name: string | null;
          change_summary: Record<string, unknown>;
          correlation_uuid: string;
          created_at: string;
          total_count: number;
        }>;
      };
      onboard_school: {
        Args: {
          p_name: string;
          p_school_code: string | null;
          p_school_year_name: string;
          p_school_year_starts_on: string;
          p_school_year_ends_on: string;
          p_term_name: string;
          p_term_ends_on: string;
          p_timezone?: string;
        };
        Returns: SchoolContextApiRow[];
      };
      claim_school_invitation: {
        Args: { p_claim_code: string };
        Returns: SchoolContextApiRow[];
      };
      invite_school_member: {
        Args: {
          p_school_uuid: string;
          p_email: string;
          p_role_code: string;
          p_expires_in_days?: number;
        };
        Returns: {
          invitation_uuid: string;
          email: string;
          role_code: string;
          expires_at: string;
          claim_code: string;
        }[];
      };
      list_school_invitations: {
        Args: { p_school_uuid: string };
        Returns: InvitationApiRow[];
      };
      prepare_invitation_delivery: {
        Args: {
          p_school_uuid: string;
          p_invitation_uuid: string;
          p_claim_code: string;
        };
        Returns: Array<{
          invitation_uuid: string;
          email: string;
          school_name: string;
          role_code: string;
          expires_at: string;
        }>;
      };
      revoke_school_invitation: {
        Args: { p_school_uuid: string; p_invitation_uuid: string };
        Returns: { invitation_uuid: string; status: string }[];
      };
      list_school_members: {
        Args: { p_school_uuid: string };
        Returns: Array<{
          membership_uuid: string;
          display_name: string;
          email: string;
          status: 'active' | 'suspended';
          role_codes: string[];
          is_current_user: boolean;
          joined_at: string;
          updated_at: string;
        }>;
      };
      update_school_member: {
        Args: {
          p_school_uuid: string;
          p_membership_uuid: string;
          p_role_codes: string[];
          p_status: 'active' | 'suspended';
        };
        Returns: Array<{
          membership_uuid: string;
          display_name: string;
          email: string;
          status: 'active' | 'suspended';
          role_codes: string[];
          is_current_user: boolean;
          joined_at: string;
          updated_at: string;
        }>;
      };
      list_teacher_account_link_options: {
        Args: { p_school_uuid: string; p_teacher_uuid: string };
        Returns: TeacherAccountLinkOptionApiRow[];
      };
      set_teacher_account_link: {
        Args: {
          p_school_uuid: string;
          p_teacher_uuid: string;
          p_membership_uuid?: string | null;
        };
        Returns: Array<{
          teacher_uuid: string;
          membership_uuid: string | null;
          display_name: string | null;
          email: string | null;
        }>;
      };
      get_my_teacher_portal_context: {
        Args: { p_school_uuid: string };
        Returns: TeacherPortalContextApiRow[];
      };
      list_my_published_schedule: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: TeacherPortalScheduleEntryApiRow[];
      };
      list_my_teacher_availability: {
        Args: { p_school_uuid: string; p_academic_term_uuid: string };
        Returns: TeacherPortalAvailabilityApiRow[];
      };
      save_my_teacher_availability: {
        Args: {
          p_school_uuid: string;
          p_academic_term_uuid: string;
          p_day_of_week: number;
          p_starts_at_minute: number;
          p_ends_at_minute: number;
          p_availability_type: 'available' | 'unavailable' | 'preferred';
          p_note: string;
          p_availability_uuid?: string | null;
        };
        Returns: Array<{ availability_uuid: string }>;
      };
      archive_my_teacher_availability: {
        Args: { p_school_uuid: string; p_availability_uuid: string };
        Returns: Array<{ availability_uuid: string; archived_at: string }>;
      };
      list_my_teacher_absences: {
        Args: { p_school_uuid: string };
        Returns: TeacherAbsenceApiRow[];
      };
      submit_my_teacher_absence: {
        Args: {
          p_school_uuid: string;
          p_absence_date: string;
          p_category: TeacherAbsenceApiRow['category'];
          p_reason: string;
        };
        Returns: Array<{ absence_uuid: string; status: string }>;
      };
      cancel_my_teacher_absence: {
        Args: { p_school_uuid: string; p_absence_uuid: string };
        Returns: Array<{ absence_uuid: string; status: string }>;
      };
      get_my_profile: {
        Args: Record<never, never>;
        Returns: { uuid: string; display_name: string; email: string }[];
      };
    };
    Enums: Record<never, never>;
    CompositeTypes: Record<never, never>;
  };
}
