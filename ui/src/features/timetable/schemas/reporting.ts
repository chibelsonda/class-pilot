import { z } from 'zod';
import { emptyOrUuidSchema } from '@/shared/schemas/identifiers';

export const reportOptionsSchema = z.object({
  comparison_version_uuid: emptyOrUuidSchema('Select a valid schedule version'),
});

export type ReportOptionsValues = z.infer<typeof reportOptionsSchema>;
