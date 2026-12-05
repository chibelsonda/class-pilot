import { describe, expect, it } from 'vitest';
import { configurationFormSchema, curriculumRequirementSchema } from '../schemas/configuration';

describe('academic configuration schemas', () => {
  it('derives a valid grade-level configuration', () => {
    const result = configurationFormSchema.safeParse({
      kind: 'grade-levels',
      grade_number: 11,
      label: 'Grade 11',
    });
    expect(result.success).toBe(true);
  });

  it('requires at least one section for a learning group', () => {
    const result = configurationFormSchema.safeParse({
      kind: 'learning-groups',
      name: 'STEM elective group',
      code: 'STEM-E1',
      section_uuids: [],
    });
    expect(result.success).toBe(false);
  });

  it('allows the learning-group code to be generated from its name', () => {
    const result = configurationFormSchema.safeParse({
      kind: 'learning-groups',
      name: 'STEM elective group',
      code: '',
      section_uuids: ['342c2d0d-9750-4e3f-b705-a36f07ce8534'],
    });
    expect(result.success).toBe(true);
  });

  it('requires an official DepEd source URL before curriculum review', () => {
    const result = configurationFormSchema.safeParse({
      kind: 'curricula',
      name: 'MATATAG configuration',
      version_label: 'SY 2026–2027',
      verification_status: 'pending_review',
      policy_reference: 'Local memorandum only',
    });

    expect(result.error?.flatten().fieldErrors.policy_reference).toEqual([
      'Enter the official HTTPS deped.gov.ph source URL for review',
    ]);
  });

  it('accepts an official DepEd subdomain source for curriculum review', () => {
    const result = configurationFormSchema.safeParse({
      kind: 'curricula',
      name: 'MATATAG configuration',
      version_label: 'SY 2026–2027',
      verification_status: 'pending_review',
      policy_reference: 'https://ozamiz.deped.gov.ph/wp-content/uploads/2026/04/DM-208-S.-2026.pdf',
    });

    expect(result.success).toBe(true);
  });

  it('rejects invalid curriculum meeting limits', () => {
    const result = curriculumRequirementSchema.safeParse({
      subject_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
      grade_level_uuid: 'c9a55a78-5505-4e96-a7b6-5dce1ef25049',
      required_instructional_minutes: 300,
      meetings_per_week: 0,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
      required_room_type: '',
    });
    expect(result.success).toBe(false);
  });

  it('allows only 45- or 60-minute curriculum meetings', () => {
    const valid = curriculumRequirementSchema.safeParse({
      subject_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
      grade_level_uuid: 'c9a55a78-5505-4e96-a7b6-5dce1ef25049',
      required_instructional_minutes: 225,
      meetings_per_week: 5,
      meeting_duration_minutes: 45,
      consecutive_periods: 1,
      required_room_type: '',
    });
    const invalid = curriculumRequirementSchema.safeParse({
      subject_uuid: '342c2d0d-9750-4e3f-b705-a36f07ce8534',
      grade_level_uuid: 'c9a55a78-5505-4e96-a7b6-5dce1ef25049',
      required_instructional_minutes: 240,
      meetings_per_week: 5,
      meeting_duration_minutes: 48,
      consecutive_periods: 1,
      required_room_type: '',
    });

    expect(valid.success).toBe(true);
    expect(invalid.error?.flatten().fieldErrors.meeting_duration_minutes).toEqual([
      'Meeting duration must be 45 or 60 minutes',
    ]);
  });

  it('names required curriculum selections', () => {
    const result = curriculumRequirementSchema.safeParse({
      subject_uuid: '',
      grade_level_uuid: '',
      required_instructional_minutes: 300,
      meetings_per_week: 5,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
      required_room_type: '',
    });

    expect(result.error?.flatten().fieldErrors).toMatchObject({
      subject_uuid: ['Select a subject'],
      grade_level_uuid: ['Select a grade level'],
    });
  });
});
