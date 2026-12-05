import { z } from 'zod';

export const optimizationPresetSchema = z.enum([
  'balanced',
  'teacher_friendly',
  'section_friendly',
  'room_efficient',
  'minimal_changes',
  'custom',
]);

const weightSchema = z.coerce.number().int().min(0, 'Use 0–100').max(100, 'Use 0–100');

export const schedulingPolicySchema = z.object({
  name: z.string().trim().min(2, 'Name is required').max(120),
  optimization_preset: optimizationPresetSchema,
  max_consecutive_periods: z.coerce.number().int().min(1).max(12),
  minimize_teacher_gaps_weight: weightSchema,
  minimize_section_gaps_weight: weightSchema,
  distribute_subjects_weight: weightSchema,
  minimize_room_transfers_weight: weightSchema,
  preferred_periods_weight: weightSchema,
  reduce_consecutive_weight: weightSchema,
  designated_rooms_weight: weightSchema,
  balance_early_late_weight: weightSchema,
  preserve_existing_weight: weightSchema,
});

export type SchedulingPolicyValues = z.infer<typeof schedulingPolicySchema>;

export const policyPresetValues: Record<
  Exclude<SchedulingPolicyValues['optimization_preset'], 'custom'>,
  Omit<SchedulingPolicyValues, 'name' | 'optimization_preset' | 'max_consecutive_periods'>
> = {
  balanced: {
    minimize_teacher_gaps_weight: 70,
    minimize_section_gaps_weight: 70,
    distribute_subjects_weight: 80,
    minimize_room_transfers_weight: 40,
    preferred_periods_weight: 60,
    reduce_consecutive_weight: 60,
    designated_rooms_weight: 50,
    balance_early_late_weight: 35,
    preserve_existing_weight: 90,
  },
  teacher_friendly: {
    minimize_teacher_gaps_weight: 100,
    minimize_section_gaps_weight: 45,
    distribute_subjects_weight: 70,
    minimize_room_transfers_weight: 75,
    preferred_periods_weight: 100,
    reduce_consecutive_weight: 90,
    designated_rooms_weight: 50,
    balance_early_late_weight: 70,
    preserve_existing_weight: 80,
  },
  section_friendly: {
    minimize_teacher_gaps_weight: 45,
    minimize_section_gaps_weight: 100,
    distribute_subjects_weight: 100,
    minimize_room_transfers_weight: 35,
    preferred_periods_weight: 45,
    reduce_consecutive_weight: 50,
    designated_rooms_weight: 65,
    balance_early_late_weight: 60,
    preserve_existing_weight: 80,
  },
  room_efficient: {
    minimize_teacher_gaps_weight: 45,
    minimize_section_gaps_weight: 55,
    distribute_subjects_weight: 60,
    minimize_room_transfers_weight: 100,
    preferred_periods_weight: 35,
    reduce_consecutive_weight: 45,
    designated_rooms_weight: 100,
    balance_early_late_weight: 30,
    preserve_existing_weight: 75,
  },
  minimal_changes: {
    minimize_teacher_gaps_weight: 35,
    minimize_section_gaps_weight: 35,
    distribute_subjects_weight: 40,
    minimize_room_transfers_weight: 30,
    preferred_periods_weight: 35,
    reduce_consecutive_weight: 35,
    designated_rooms_weight: 40,
    balance_early_late_weight: 25,
    preserve_existing_weight: 100,
  },
};
