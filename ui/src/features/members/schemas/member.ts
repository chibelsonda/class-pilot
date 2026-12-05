import { z } from 'zod';

export const schoolRoleCodeSchema = z.enum([
  'school_administrator',
  'principal',
  'school_scheduler',
  'department_head',
  'teacher',
  'viewer',
]);

export const memberLifecycleSchema = z.object({
  role_codes: z
    .array(schoolRoleCodeSchema)
    .min(1, 'Select at least one role')
    .max(6, 'Select no more than six roles'),
  status: z.enum(['active', 'suspended']),
});

export type SchoolRoleCode = z.infer<typeof schoolRoleCodeSchema>;
export type MemberLifecycleValues = z.infer<typeof memberLifecycleSchema>;
