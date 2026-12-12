import { z } from 'zod';

const nullableUuid = z.preprocess(
  (value: string | null | undefined) => (value === '' || value === undefined ? null : value),
  z.string().uuid().nullable(),
);

export const solverSettingsSchema = z.object({
  seed: z.coerce.number().int().min(-2147483648).max(2147483647),
  time_limit_ms: z.coerce
    .number()
    .int()
    .min(1000, 'Use at least one second')
    .max(300000, 'Use at most five minutes'),
});

export const generationSettingsSchema = solverSettingsSchema
  .extend({
    base_schedule_version_uuid: nullableUuid.default(null),
    regeneration_scope: z.enum(['full', 'teacher', 'section']).default('full'),
    scope_resource_uuid: nullableUuid.default(null),
  })
  .superRefine((value, context) => {
    if (value.regeneration_scope === 'full') return;
    if (!value.base_schedule_version_uuid) {
      context.addIssue({
        code: 'custom',
        path: ['base_schedule_version_uuid'],
        message: 'Select a starting version for partial regeneration',
      });
    }
    if (!value.scope_resource_uuid) {
      context.addIssue({
        code: 'custom',
        path: ['scope_resource_uuid'],
        message: `Select a ${value.regeneration_scope}`,
      });
    }
  });

export type GenerationSettings = z.infer<typeof generationSettingsSchema>;
