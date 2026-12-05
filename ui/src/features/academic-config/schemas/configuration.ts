import { z } from 'zod';
import { nullableUuidSchema, requiredUuidSchema } from '@/shared/schemas/identifiers';
import {
  isSupportedMeetingDuration,
  SUPPORTED_MEETING_DURATION_MESSAGE,
} from '@/shared/lib/schedulingDurations';

export const configurationKindSchema = z.enum(['grade-levels', 'curricula', 'learning-groups']);
export type ConfigurationKind = z.infer<typeof configurationKindSchema>;

const optionalDateSchema = z.preprocess(
  (value) => (value === '' || value === undefined ? null : value),
  z.iso.date('Enter a valid date').nullable(),
);

const officialDepedUrlPattern = /^https:\/\/(?:[a-z0-9-]+\.)*deped\.gov\.ph\//i;

export const configurationFormSchema = z
  .object({
    kind: configurationKindSchema,
    grade_number: z.coerce.number().int().min(7).max(12).default(7),
    label: z.string().trim().max(80).default(''),
    name: z.string().trim().max(150).default(''),
    description: z.string().trim().max(1000).default(''),
    version_label: z.string().trim().max(80).default(''),
    effective_from: optionalDateSchema,
    effective_to: optionalDateSchema,
    verification_status: z.enum(['sample', 'unverified', 'pending_review']).default('unverified'),
    policy_reference: z.string().trim().max(250).default(''),
    version_is_active: z.boolean().default(true),
    code: z.string().trim().max(40).default(''),
    group_type: z
      .enum(['elective', 'subgroup', 'cross_section', 'combined'])
      .default('cross_section'),
    academic_term_uuid: nullableUuidSchema.default(null),
    section_uuids: z.array(requiredUuidSchema('Select a valid section')).default([]),
  })
  .superRefine((value, context) => {
    if (value.kind === 'grade-levels' && value.label.length < 2) {
      context.addIssue({ code: 'custom', path: ['label'], message: 'Label is required' });
    }
    if (value.kind === 'curricula') {
      if (value.name.length < 2) {
        context.addIssue({ code: 'custom', path: ['name'], message: 'Name is required' });
      }
      if (!value.version_label) {
        context.addIssue({
          code: 'custom',
          path: ['version_label'],
          message: 'Version label is required',
        });
      }
      if (value.effective_from && value.effective_to && value.effective_from > value.effective_to) {
        context.addIssue({
          code: 'custom',
          path: ['effective_to'],
          message: 'End date must be on or after the start date',
        });
      }
      if (
        value.verification_status === 'pending_review' &&
        !officialDepedUrlPattern.test(value.policy_reference)
      ) {
        context.addIssue({
          code: 'custom',
          path: ['policy_reference'],
          message: 'Enter the official HTTPS deped.gov.ph source URL for review',
        });
      }
    }
    if (value.kind === 'learning-groups') {
      if (value.name.length < 2) {
        context.addIssue({ code: 'custom', path: ['name'], message: 'Name is required' });
      }
      if (value.section_uuids.length < 1) {
        context.addIssue({
          code: 'custom',
          path: ['section_uuids'],
          message: 'Select at least one section',
        });
      }
    }
  });

export type ConfigurationFormValues = z.infer<typeof configurationFormSchema>;

export const curriculumRequirementSchema = z.object({
  subject_uuid: requiredUuidSchema('Select a subject'),
  grade_level_uuid: requiredUuidSchema('Select a grade level'),
  required_instructional_minutes: z.coerce.number().int().min(1).max(10000),
  meetings_per_week: z.coerce.number().int().min(1).max(20),
  meeting_duration_minutes: z.coerce
    .number()
    .int()
    .refine(isSupportedMeetingDuration, SUPPORTED_MEETING_DURATION_MESSAGE),
  consecutive_periods: z.coerce.number().int().min(1).max(6),
  required_room_type: z.string().trim().max(100).default(''),
});

export type CurriculumRequirementValues = z.infer<typeof curriculumRequirementSchema>;
