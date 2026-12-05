import { z } from 'zod';

export const invitationSchema = z.object({
  email: z.string().trim().email('Enter a valid email address'),
  role_code: z.enum([
    'school_administrator',
    'principal',
    'school_scheduler',
    'department_head',
    'teacher',
    'viewer',
  ]),
});
