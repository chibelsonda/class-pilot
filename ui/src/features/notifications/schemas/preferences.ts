import { z } from 'zod';

export const notificationPreferencesSchema = z
  .object({
    schedule_submitted: z.boolean(),
    schedule_approved: z.boolean(),
    schedule_changes_requested: z.boolean(),
    schedule_published: z.boolean(),
    email_enabled: z.boolean(),
  })
  .strict();

export type NotificationPreferencesValues = z.infer<typeof notificationPreferencesSchema>;
