import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';
import { schoolTypeSchema } from './schoolProfile';

export const backendSchoolProfileSchema = z.object({
  school_uuid: uuidSchema,
  name: z.string().min(1),
  school_code: z.string().nullable().default(null),
  school_type: schoolTypeSchema,
  region: z.string().nullable().default(null),
  schools_division: z.string().nullable().default(null),
  district: z.string().nullable().default(null),
  address: z.string().nullable().default(null),
  school_head_name: z.string().nullable().default(null),
  contact_email: z.string().nullable().default(null),
  contact_phone: z.string().nullable().default(null),
  logo_asset_uuid: uuidSchema.nullable().default(null),
  supported_grade_levels: z.array(z.number().int().min(7).max(12)),
  timezone: z.literal('Asia/Manila'),
  status: z.enum(['active', 'inactive', 'suspended', 'archived']),
  can_manage: z.boolean(),
});
