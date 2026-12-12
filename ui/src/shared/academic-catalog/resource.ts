import { z } from 'zod';
import { nullableUuidSchema } from '@/shared/schemas/identifiers';
import { DEFAULT_SUBJECT_COLOR } from './subjectColors';

export const resourceKindSchema = z.enum(['departments', 'subjects', 'sections', 'rooms']);
export type ResourceKind = z.infer<typeof resourceKindSchema>;

export const resourceFormSchema = z
  .object({
    kind: resourceKindSchema,
    name: z.string().trim().min(1, 'Name is required').max(150),
    code: z.string().trim().max(40).default(''),
    department_uuid: nullableUuidSchema,
    required_room_type: z.string().trim().max(100).default(''),
    color: z
      .string()
      .regex(/^#[0-9A-Fa-f]{6}$/, 'Choose a valid color')
      .default(DEFAULT_SUBJECT_COLOR),
    grade_level_uuid: nullableUuidSchema.default(null),
    student_count: z.coerce.number().int().min(0).max(500).default(0),
    room_type: z.string().trim().max(100).default(''),
    capacity: z.coerce.number().int().min(1).max(1000).default(40),
  })
  .superRefine((value, context) => {
    if (value.kind === 'sections' && !value.grade_level_uuid) {
      context.addIssue({
        code: 'custom',
        path: ['grade_level_uuid'],
        message: 'Select a grade level',
      });
    }
    if (value.kind === 'rooms' && value.name.length < 2) {
      context.addIssue({ code: 'custom', path: ['name'], message: 'Use at least two characters' });
    }
    if (value.kind === 'rooms' && value.room_type.length < 2) {
      context.addIssue({ code: 'custom', path: ['room_type'], message: 'Room type is required' });
    }
  });

export type ResourceFormValues = z.infer<typeof resourceFormSchema>;
