import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

const dateSchema = z.iso.date();

export const backendSchoolYearSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  name: z.string(),
  starts_on: dateSchema,
  ends_on: dateSchema,
  is_active: z.boolean(),
  archived_at: z.string().nullable().default(null),
});

export const backendAcademicTermSchema = z.object({
  uuid: uuidSchema,
  school_uuid: uuidSchema,
  school_year_uuid: uuidSchema,
  name: z.string(),
  sequence: z.number().int(),
  starts_on: dateSchema,
  ends_on: dateSchema,
  is_active: z.boolean(),
  archived_at: z.string().nullable().default(null),
});

export const backendDepedCalendarSetupSchema = z.object({
  school_year_uuid: uuidSchema,
  school_year_starts_on: dateSchema,
  school_year_ends_on: dateSchema,
  academic_term_count: z.number().int().nonnegative(),
});

export type BackendSchoolYear = z.infer<typeof backendSchoolYearSchema>;
export type BackendAcademicTerm = z.infer<typeof backendAcademicTermSchema>;
export type BackendDepedCalendarSetup = z.infer<typeof backendDepedCalendarSetupSchema>;
