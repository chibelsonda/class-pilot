import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';
import { importResourceTypeSchema } from './import';

export const backendImportErrorSchema = z.object({
  row_number: z.number().int(),
  field_name: z.string().nullable(),
  message: z.string(),
  row_data: z.record(z.string(), z.unknown()),
});

export const backendImportJobSchema = z.object({
  uuid: uuidSchema,
  resource_type: importResourceTypeSchema,
  file_name: z.string(),
  status: z.enum(['processing', 'completed', 'failed']),
  row_count: z.number().int(),
  imported_count: z.number().int(),
  error_count: z.number().int(),
  created_at: z.string(),
  completed_at: z.string().nullable(),
});

export const backendImportResultSchema = z.object({
  job_uuid: uuidSchema,
  status: z.enum(['completed', 'failed']),
  row_count: z.number().int(),
  imported_count: z.number().int(),
  error_count: z.number().int(),
  errors: z.array(backendImportErrorSchema),
});
