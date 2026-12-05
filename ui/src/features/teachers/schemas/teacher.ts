import { z } from 'zod';
import { requiredUuidSchema } from '@/shared/schemas/identifiers';

export const createTeacherSchema = z.object({
  school_uuid: requiredUuidSchema('Select a school'),
  department_uuid: requiredUuidSchema('Select a valid department').nullable(),
  employee_number: z.string().trim().max(50).optional(),
  first_name: z.string().trim().min(1, 'First name is required').max(100),
  middle_name: z.string().trim().max(100).optional(),
  last_name: z.string().trim().min(1, 'Last name is required').max(100),
  email: z.union([z.string().email(), z.literal('')]).optional(),
  remove_photo: z.boolean().default(false),
});

export const teacherPhotoSchema = z
  .instanceof(File)
  .refine((file) => file.size <= 2 * 1024 * 1024, 'Photo must be 2 MB or smaller')
  .refine(
    (file) => ['image/png', 'image/jpeg', 'image/webp'].includes(file.type),
    'Use a PNG, JPEG, or WebP image',
  );

export type CreateTeacherInput = z.infer<typeof createTeacherSchema>;
