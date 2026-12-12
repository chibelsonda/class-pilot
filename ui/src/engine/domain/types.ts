import type { UUID } from '@/shared/schemas/identifiers';

export type DayOfWeek = 1 | 2 | 3 | 4 | 5 | 6;
export type SolverStatus =
  | 'validating'
  | 'running'
  | 'feasible'
  | 'partial'
  | 'infeasible'
  | 'timeout'
  | 'cancelled'
  | 'failed';

export interface TimeRange {
  start_minute: number;
  end_minute: number;
}

export interface AvailabilityWindow extends TimeRange {
  day: DayOfWeek;
}

export interface TeacherResource {
  uuid: UUID;
  display_name: string;
  qualified_subject_uuids: UUID[];
  availability: AvailabilityWindow[];
  preferred_availability: AvailabilityWindow[];
  max_daily_minutes: number;
  max_weekly_minutes: number;
}

export interface RoomResource {
  uuid: UUID;
  name: string;
  room_type: string;
  capacity: number;
  availability: AvailabilityWindow[];
}

export interface TimeSlot extends TimeRange {
  uuid: UUID;
  shift_uuid: UUID;
  day: DayOfWeek;
  is_instructional: boolean;
}

export interface TeachingAssignment {
  uuid: UUID;
  teacher_uuid: UUID;
  subject_uuid: UUID;
  subject_code: string;
  subject_name: string;
  section_uuid: UUID;
  section_resource_uuids: UUID[];
  allowed_time_slot_uuids: UUID[];
  section_name: string;
  student_count: number;
  required_room_type: string | null;
  preferred_room_uuid: UUID | null;
  meetings_per_week: number;
  meeting_duration_minutes: number;
  consecutive_periods: number;
}

export interface SchedulingPolicy {
  optimization_preset:
    | 'balanced'
    | 'teacher_friendly'
    | 'section_friendly'
    | 'room_efficient'
    | 'minimal_changes'
    | 'custom';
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
}

export const DEFAULT_SCHEDULING_POLICY: SchedulingPolicy = {
  optimization_preset: 'balanced',
  max_consecutive_periods: 4,
  minimize_teacher_gaps_weight: 70,
  minimize_section_gaps_weight: 70,
  distribute_subjects_weight: 80,
  minimize_room_transfers_weight: 40,
  preferred_periods_weight: 60,
  reduce_consecutive_weight: 60,
  designated_rooms_weight: 50,
  balance_early_late_weight: 35,
  preserve_existing_weight: 90,
};

export interface LockedScheduleEntry {
  uuid: UUID;
  assignment_uuid: UUID;
  meeting_index: number;
  time_slot_uuid: UUID;
  room_uuid: UUID;
  is_locked: true;
  persisted_is_locked: boolean;
}

export interface SchedulingProblem {
  schema_version: 1;
  school_uuid: UUID;
  school_year_uuid: UUID;
  academic_term_uuid: UUID;
  input_revision?: number | undefined;
  seed: number;
  time_limit_ms: number;
  policy: SchedulingPolicy;
  teachers: TeacherResource[];
  rooms: RoomResource[];
  time_slots: TimeSlot[];
  assignments: TeachingAssignment[];
  locked_entries: LockedScheduleEntry[];
}

export interface Meeting {
  key: string;
  assignment_uuid: UUID;
  meeting_index: number;
  teacher_uuid: UUID;
  subject_uuid: UUID;
  subject_name: string;
  section_uuid: UUID;
  section_resource_uuids: UUID[];
  allowed_time_slot_uuids: UUID[];
  section_name: string;
  student_count: number;
  required_room_type: string | null;
  preferred_room_uuid: UUID | null;
  duration_minutes: number;
  consecutive_periods: number;
}

export interface Candidate {
  time_slot_uuid: UUID;
  time_slot_uuids: UUID[];
  room_uuid: UUID;
  day: DayOfWeek;
  start_minute: number;
  end_minute: number;
  score: number;
}

export interface ScheduleEntry {
  assignment_uuid: UUID;
  meeting_index: number;
  teacher_uuid: UUID;
  subject_uuid: UUID;
  section_uuid: UUID;
  section_resource_uuids: UUID[];
  room_uuid: UUID;
  time_slot_uuid: UUID;
  time_slot_uuids: UUID[];
  day: DayOfWeek;
  start_minute: number;
  end_minute: number;
  is_locked: boolean;
}

export type DiagnosticCode =
  | 'invalid_time_range'
  | 'missing_resource'
  | 'teacher_unqualified'
  | 'no_candidate'
  | 'teacher_conflict'
  | 'section_conflict'
  | 'room_conflict'
  | 'teacher_unavailable'
  | 'room_unavailable'
  | 'room_unsuitable'
  | 'room_capacity'
  | 'teaching_load'
  | 'consecutive_teaching_limit'
  | 'duplicate_meeting'
  | 'invalid_candidate'
  | 'locked_entry_changed'
  | 'soft_preference'
  | 'incomplete_schedule';

export interface SchedulingDiagnostic {
  code: DiagnosticCode;
  severity: 'error' | 'warning';
  message: string;
  entity_uuids: UUID[];
  meeting_key?: string;
}

export interface SolverProgress {
  status: SolverStatus;
  assigned: number;
  total: number;
  explored_nodes: number;
  elapsed_ms: number;
}

export interface SolverResult extends SolverProgress {
  entries: ScheduleEntry[];
  diagnostics: SchedulingDiagnostic[];
  seed: number;
}

export interface SolverOptions {
  isCancelled?: () => boolean;
  onProgress?: (progress: SolverProgress) => void;
  now?: () => number;
}
