import { z } from 'zod';
import { requiredUuidSchema } from '@/shared/schemas/identifiers';

export const teacherSpecializationsSchema = z.object({
  subject_uuids: z
    .array(requiredUuidSchema('Select a valid qualified subject'))
    .min(1, 'Select at least one qualified subject'),
});

export type TeacherSpecializationsValues = z.infer<typeof teacherSpecializationsSchema>;
