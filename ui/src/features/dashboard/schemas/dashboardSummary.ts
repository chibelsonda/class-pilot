import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const dashboardSummarySchema = z.object({
  school_uuid: uuidSchema,
  teacher_count: z.number().int().nonnegative(),
  department_count: z.number().int().nonnegative(),
  subject_count: z.number().int().nonnegative(),
  section_count: z.number().int().nonnegative(),
  room_count: z.number().int().nonnegative(),
  assignment_count: z.number().int().nonnegative(),
  schedule_version_count: z.number().int().nonnegative(),
  published_schedule_count: z.number().int().nonnegative(),
});

export type DashboardSummaryDto = z.infer<typeof dashboardSummarySchema>;
