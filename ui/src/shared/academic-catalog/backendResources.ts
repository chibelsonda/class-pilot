import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

const pagedResponseSchema = <T extends z.ZodType>(itemSchema: T) =>
  z.object({
    success: z.literal(true),
    data: z.object({
      items: z.array(itemSchema),
      total: z.number().int().nonnegative(),
    }),
  });

export const backendDepartmentSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  name: z.string(),
  code: z.string().nullable().default(null),
  is_active: z.boolean(),
});

export const backendSubjectSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  department_uuid: uuidSchema.nullable().default(null),
  code: z.string(),
  name: z.string(),
  required_room_type: z.string().nullable().default(null),
  color: z.string(),
  is_active: z.boolean(),
});

export const backendSectionSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  school_year_uuid: uuidSchema,
  code: z.string(),
  name: z.string(),
  grade_level: z.number().int(),
  grade_level_uuid: uuidSchema,
  student_count: z.number().int().nonnegative(),
  is_active: z.boolean(),
});

export const backendRoomSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  code: z.string(),
  name: z.string(),
  room_type: z.string(),
  capacity: z.number().int().positive(),
  is_active: z.boolean(),
});

export const backendDepartmentPageSchema = pagedResponseSchema(backendDepartmentSchema);
export const backendSubjectPageSchema = pagedResponseSchema(backendSubjectSchema);
export const backendSectionPageSchema = pagedResponseSchema(backendSectionSchema);
export const backendRoomPageSchema = pagedResponseSchema(backendRoomSchema);

export type BackendDepartmentPage = z.infer<typeof backendDepartmentPageSchema>['data'];
export type BackendSubjectPage = z.infer<typeof backendSubjectPageSchema>['data'];
export type BackendSectionPage = z.infer<typeof backendSectionPageSchema>['data'];
export type BackendRoomPage = z.infer<typeof backendRoomPageSchema>['data'];
