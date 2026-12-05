import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendSchedulingReadinessSchema = z.object({
  code: z.string().min(1),
  severity: z.enum(['error', 'warning']),
  entity_type: z.string().min(1),
  entity_uuid: uuidSchema,
  message: z.string().min(1),
});

export type BackendSchedulingReadiness = z.infer<typeof backendSchedulingReadinessSchema>;
