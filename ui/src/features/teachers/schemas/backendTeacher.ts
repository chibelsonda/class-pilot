import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendTeacherSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  department_uuid: uuidSchema.nullable().default(null),
  employee_number: z.string().nullable().default(null),
  first_name: z.string(),
  middle_name: z.string().nullable().default(null),
  last_name: z.string(),
  email: z.string().nullable().default(null),
  photo_asset_uuid: uuidSchema.nullable().default(null),
  is_active: z.boolean(),
});

export const backendTeacherPageSchema = z.object({
  success: z.literal(true),
  data: z.object({
    items: z.array(backendTeacherSchema),
    total: z.number().int().nonnegative(),
  }),
});

export type BackendTeacherPage = z.infer<typeof backendTeacherPageSchema>['data'];
