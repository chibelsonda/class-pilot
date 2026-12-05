import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendTeacherSpecializationOptionSchema = z.object({
  subject_uuid: uuidSchema,
  subject_code: z.string(),
  subject_name: z.string(),
  department_name: z.string().nullable().default(null),
  is_selected: z.boolean(),
});

export type BackendTeacherSpecializationOption = z.infer<
  typeof backendTeacherSpecializationOptionSchema
>;

export const backendTeacherSpecializationOptionsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendTeacherSpecializationOptionSchema),
});

export const backendTeacherSpecializationsSavedResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({
    teacher_uuid: uuidSchema,
    subject_count: z.number().int().nonnegative(),
  }),
});
