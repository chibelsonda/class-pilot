import { describe, expect, it } from 'vitest';
import { backendTeachingAssignmentSchema } from './backendSchedulingDetails';

describe('backend teaching assignment contract', () => {
  it('normalizes omitted nullable fields from older API responses', () => {
    const assignment = backendTeachingAssignmentSchema.parse({
      uuid: '60000000-0000-4000-8000-000000000001',
      school_uuid: '10000000-0000-4000-8000-000000000001',
      academic_term_uuid: '30000000-0000-4000-8000-000000000001',
      teacher_uuid: '40000000-0000-4000-8000-000000000001',
      teacher_name: 'Alex Santos',
      subject_uuid: '50000000-0000-4000-8000-000000000001',
      subject_code: 'ENG10',
      subject_name: 'English 10',
      target_type: 'section',
      target_uuid: '70000000-0000-4000-8000-000000000001',
      target_name: 'Grade 10 - A',
      meetings_per_week: 4,
      meeting_duration_minutes: 45,
      consecutive_periods: 1,
      is_locked: false,
    });

    expect(assignment).toMatchObject({
      required_instructional_minutes: null,
      required_room_type: null,
      preferred_room_uuid: null,
      preferred_room_name: null,
    });
  });
});
