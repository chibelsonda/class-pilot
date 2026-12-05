import { z } from 'zod';

export const onboardingSchema = z
  .object({
    name: z.string().trim().min(2, 'School name is required').max(200),
    school_code: z.string().trim().max(50).optional(),
    school_year_name: z.string().trim().min(2, 'School year name is required').max(100),
    school_year_starts_on: z.iso.date('Enter a valid start date'),
    school_year_ends_on: z.iso.date('Enter a valid end date'),
    term_name: z.string().trim().min(2, 'Term name is required').max(100),
    term_ends_on: z.iso.date('Enter a valid term end date'),
  })
  .refine((value) => value.school_year_starts_on < value.school_year_ends_on, {
    message: 'End date must be after the start date',
    path: ['school_year_ends_on'],
  })
  .refine(
    (value) =>
      value.term_ends_on >= value.school_year_starts_on &&
      value.term_ends_on < value.school_year_ends_on,
    { message: 'Term 1 must end before the school year ends', path: ['term_ends_on'] },
  );

export const claimInvitationSchema = z.object({
  claim_code: z
    .string()
    .trim()
    .regex(/^[0-9a-f]{48}$/i, 'Enter the 48-character invitation code'),
});

export type OnboardingInput = z.infer<typeof onboardingSchema>;
