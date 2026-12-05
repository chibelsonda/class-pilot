import { describe, expect, it } from 'vitest';
import { getReadinessDestination } from './readinessNavigation';

describe('getReadinessDestination', () => {
  it.each([
    ['no_shifts', 'shifts'],
    ['no_instructional_slots', 'shifts'],
    ['section_without_shift', 'shifts'],
    ['duration_without_slot', 'shifts'],
    ['teacher_without_availability', 'teacher-availability'],
    ['no_assignments', 'teaching-assignments'],
    ['teacher_unqualified', 'teaching-assignments'],
    ['teacher_weekly_overload', 'teaching-assignments'],
    ['instructional_minutes_mismatch', 'teaching-assignments'],
    ['missing_room_type', 'rooms'],
    ['deped_calendar_policy_missing', 'school-years'],
    ['deped_school_year_dates', 'school-years'],
    ['deped_three_term_calendar', 'academic-terms'],
    ['deped_term_boundaries', 'academic-terms'],
    ['deped_term_overlap', 'academic-terms'],
    ['deped_verified_curriculum_missing', 'curricula'],
    ['deped_curriculum_requirement_mismatch', 'curricula'],
  ] as const)('maps %s to %s', (code, routeName) => {
    expect(getReadinessDestination(code)?.routeName).toBe(routeName);
  });

  it('leaves unknown diagnostics non-actionable', () => {
    expect(getReadinessDestination('future_diagnostic')).toBeNull();
  });
});
