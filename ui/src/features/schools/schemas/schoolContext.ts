import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const schoolContextSchema = z.object({
  school_uuid: uuidSchema,
  membership_uuid: uuidSchema,
  name: z.string(),
  school_code: z.string().nullable().default(null),
  timezone: z.string(),
  role_codes: z.array(z.string()),
  school_year_uuid: uuidSchema.nullable().default(null),
  school_year_name: z.string().nullable().default(null),
  academic_term_uuid: uuidSchema.nullable().default(null),
  academic_term_name: z.string().nullable().default(null),
});

export const schoolContextListSchema = z.array(schoolContextSchema);
export type SchoolContextDto = z.infer<typeof schoolContextSchema>;
