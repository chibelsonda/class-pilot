import { z } from 'zod';
import { emptyOrUuidSchema } from '@/shared/schemas/identifiers';

const clockTimeSchema = z
  .string()
  .regex(
    /^([01]\d|2[0-3]):(?:00|15|30|45)$/,
    'Use 15-minute increments (:00, :15, :30, or :45).',
  );

export const teacherAccountLinkSchema = z.object({
  membership_uuid: emptyOrUuidSchema('Select a valid school member'),
});

export const personalAvailabilitySchema = z
  .object({
    day_of_week: z.coerce.number().int().min(1).max(6),
    starts_at: clockTimeSchema,
    ends_at: clockTimeSchema,
    availability_type: z.enum(['available', 'unavailable', 'preferred']),
    note: z.string().trim().max(500, 'Keep the note under 500 characters.'),
  })
  .refine((value) => clockTimeToMinute(value.starts_at) < clockTimeToMinute(value.ends_at), {
    path: ['ends_at'],
    message: 'End time must be after start time.',
  });

export const teacherAbsenceSchema = z.object({
  absence_date: z.string().date('Select a valid absence date.'),
  category: z.enum(['sick', 'personal', 'official_business', 'emergency', 'other']),
  reason: z
    .string()
    .trim()
    .min(3, 'Provide a brief reason.')
    .max(500, 'Keep the reason under 500 characters.'),
});

export function clockTimeToMinute(value: string): number {
  const [hours = 0, minutes = 0] = value.split(':').map(Number);
  return hours * 60 + minutes;
}

export function minuteToClockTime(value: number): string {
  const hours = Math.floor(value / 60)
    .toString()
    .padStart(2, '0');
  const minutes = (value % 60).toString().padStart(2, '0');
  return `${hours}:${minutes}`;
}

export type TeacherAccountLinkValues = z.infer<typeof teacherAccountLinkSchema>;
export type PersonalAvailabilityValues = z.infer<typeof personalAvailabilitySchema>;
export type TeacherAbsenceValues = z.infer<typeof teacherAbsenceSchema>;
