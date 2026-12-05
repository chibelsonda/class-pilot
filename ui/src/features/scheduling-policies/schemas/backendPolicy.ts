import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendSchedulingPolicySchema = z.object({
  uuid: uuidSchema,
  name: z.string(),
  optimization_preset: z.enum([
    'balanced',
    'teacher_friendly',
    'section_friendly',
    'room_efficient',
    'minimal_changes',
    'custom',
  ]),
  max_consecutive_periods: z.number().int(),
  minimize_teacher_gaps_weight: z.number().int(),
  minimize_section_gaps_weight: z.number().int(),
  distribute_subjects_weight: z.number().int(),
  minimize_room_transfers_weight: z.number().int(),
  preferred_periods_weight: z.number().int(),
  reduce_consecutive_weight: z.number().int(),
  designated_rooms_weight: z.number().int(),
  balance_early_late_weight: z.number().int(),
  preserve_existing_weight: z.number().int(),
  is_term_active: z.boolean(),
  updated_at: z.string(),
});

export type BackendSchedulingPolicy = z.infer<typeof backendSchedulingPolicySchema>;
