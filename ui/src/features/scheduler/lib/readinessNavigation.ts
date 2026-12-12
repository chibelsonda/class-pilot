export type ReadinessDestination = {
  routeName:
    | 'rooms'
    | 'shifts'
    | 'teacher-availability'
    | 'teaching-assignments'
    | 'school-years'
    | 'academic-terms'
    | 'curricula';
  label: string;
};

const READINESS_DESTINATIONS: Readonly<Record<string, ReadinessDestination>> = {
  no_rooms: { routeName: 'rooms', label: 'Fix in Rooms' },
  assignment_without_placement: { routeName: 'teaching-assignments', label: 'Review assignment' },
  teacher_inactive: { routeName: 'teaching-assignments', label: 'Review assignment' },
  no_shifts: { routeName: 'shifts', label: 'Fix in Shifts' },
  no_instructional_slots: { routeName: 'shifts', label: 'Fix in Shifts' },
  section_without_shift: { routeName: 'shifts', label: 'Fix in Shifts' },
  duration_without_slot: { routeName: 'shifts', label: 'Fix in Shifts' },
  teacher_without_availability: {
    routeName: 'teacher-availability',
    label: 'Fix availability',
  },
  no_assignments: {
    routeName: 'teaching-assignments',
    label: 'Fix assignments',
  },
  teacher_unqualified: {
    routeName: 'teaching-assignments',
    label: 'Fix assignment',
  },
  teacher_weekly_overload: {
    routeName: 'teaching-assignments',
    label: 'Fix assignments',
  },
  instructional_minutes_mismatch: {
    routeName: 'teaching-assignments',
    label: 'Fix assignment',
  },
  missing_room_type: { routeName: 'rooms', label: 'Fix in Rooms' },
  deped_calendar_policy_missing: {
    routeName: 'school-years',
    label: 'Review school year',
  },
  deped_school_year_dates: { routeName: 'school-years', label: 'Fix school year' },
  deped_three_term_calendar: { routeName: 'academic-terms', label: 'Fix terms' },
  deped_term_boundaries: { routeName: 'academic-terms', label: 'Fix terms' },
  deped_term_overlap: { routeName: 'academic-terms', label: 'Fix terms' },
  deped_verified_curriculum_missing: { routeName: 'curricula', label: 'Fix curriculum' },
  deped_curriculum_requirement_mismatch: {
    routeName: 'curricula',
    label: 'Review curriculum',
  },
};

export function getReadinessDestination(code: string): ReadinessDestination | null {
  return READINESS_DESTINATIONS[code] ?? null;
}
