import { z } from 'zod';
import { uuidSchema } from '@/shared/schemas/identifiers';

export const backendNotificationSchema = z.object({
  notification_uuid: uuidSchema,
  event_type: z.enum([
    'schedule_submitted',
    'schedule_approved',
    'schedule_changes_requested',
    'schedule_published',
    'substitution_assigned',
    'substitution_cancelled',
  ]),
  title: z.string().min(1),
  body: z.string().min(1),
  schedule_version_uuid: uuidSchema,
  read_at: z.string().nullable(),
  created_at: z.string(),
});

export const backendNotificationCenterSchema = z.object({
  unread_count: z.number().int().nonnegative(),
  notifications: z.array(backendNotificationSchema),
});

export const backendNotificationPreferencesSchema = z.object({
  schedule_submitted: z.boolean(),
  schedule_approved: z.boolean(),
  schedule_changes_requested: z.boolean(),
  schedule_published: z.boolean(),
  email_enabled: z.boolean(),
});
