import { z } from 'zod';

export const uuidSchema = z.string().uuid('A valid UUID is required');
export type UUID = z.infer<typeof uuidSchema>;

export const nullableUuidSchema = uuidSchema.nullable();

export function requiredUuidSchema(message: string): z.ZodString {
  return z.string({ error: message }).trim().uuid(message);
}

export function emptyOrUuidSchema(message: string): z.ZodString {
  return z
    .string({ error: message })
    .refine((value) => value === '' || uuidSchema.safeParse(value).success, { message });
}
