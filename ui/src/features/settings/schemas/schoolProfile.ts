import { z } from 'zod';

export const schoolTypeSchema = z.enum([
  'public_secondary',
  'public_integrated',
  'science_high_school',
  'private',
  'laboratory',
  'other',
]);

export const schoolProfileSchema = z.object({
  name: z.string().trim().min(2, 'School name is required').max(200),
  school_code: z.string().trim().max(50).default(''),
  school_type: schoolTypeSchema,
  region: z.string().trim().max(120).default(''),
  schools_division: z.string().trim().max(160).default(''),
  district: z.string().trim().max(160).default(''),
  address: z.string().trim().max(500).default(''),
  school_head_name: z.string().trim().max(200).default(''),
  contact_email: z.union([z.literal(''), z.email('Enter a valid email address')]).default(''),
  contact_phone: z.string().trim().max(50).default(''),
  supported_grade_levels: z
    .array(z.coerce.number().int().min(7).max(12))
    .min(1, 'Select at least one grade level'),
  timezone: z.literal('Asia/Manila'),
  remove_logo: z.boolean().default(false),
});

export const schoolLogoSchema = z
  .instanceof(File)
  .refine((file) => file.size <= 2 * 1024 * 1024, 'Logo must be 2 MB or smaller')
  .refine(
    (file) => ['image/png', 'image/jpeg', 'image/webp'].includes(file.type),
    'Use a PNG, JPEG, or WebP image',
  );

export type SchoolProfileValues = z.infer<typeof schoolProfileSchema>;
export type SchoolType = z.infer<typeof schoolTypeSchema>;
