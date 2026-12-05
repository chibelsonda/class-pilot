import { z } from 'zod';

export const periodKindSchema = z.enum(['school-years', 'academic-terms']);
export type PeriodKind = z.infer<typeof periodKindSchema>;

export const periodFormSchema = z
  .object({
    kind: periodKindSchema,
    name: z.string().trim().min(2, 'Name must contain at least two characters').max(100),
    starts_on: z.iso.date('Enter a valid start date'),
    ends_on: z.iso.date('Enter a valid end date'),
    sequence: z.coerce.number().int().min(1).max(20).default(1),
    is_active: z.boolean().default(false),
  })
  .superRefine((value, context) => {
    if (value.starts_on > value.ends_on) {
      context.addIssue({
        code: 'custom',
        path: ['ends_on'],
        message: 'End date must be on or after the start date',
      });
    }
  });

export type PeriodFormValues = z.infer<typeof periodFormSchema>;
