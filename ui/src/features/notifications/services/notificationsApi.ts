import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import type {
  NotificationCenterApiRow,
  NotificationPreferencesApiRow,
} from '@/shared/types/database';
import {
  notificationPreferencesSchema,
  type NotificationPreferencesValues,
} from '../schemas/preferences';
import {
  backendNotificationCenterSchema,
  backendNotificationPreferencesSchema,
} from '../schemas/backendNotifications';

const centerResponseSchema = z.object({
  success: z.literal(true),
  data: backendNotificationCenterSchema,
});
const preferencesResponseSchema = z.object({
  success: z.literal(true),
  data: backendNotificationPreferencesSchema,
});
const unreadCountResponseSchema = z.object({
  success: z.literal(true),
  data: z.object({ unread_count: z.number().int().nonnegative() }),
});

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function getNotificationCenter(
  schoolUuid: string,
  limit = 20,
  unreadOnly = false,
): Promise<NotificationCenterApiRow> {
  const response = await requestApi(
    `/schools/${schoolUuid}/notifications?limit=${limit}&unread_only=${unreadOnly}`,
    centerResponseSchema,
  );
  return response.data;
}

export async function markNotificationsRead(
  schoolUuid: string,
  notificationUuid: string | null = null,
): Promise<number> {
  const response = await requestApi(
    `/schools/${schoolUuid}/notifications/read`,
    unreadCountResponseSchema,
    { method: 'POST', ...jsonRequest({ notification_uuid: notificationUuid }) },
  );
  return response.data.unread_count;
}

export async function getNotificationPreferences(
  schoolUuid: string,
): Promise<NotificationPreferencesApiRow> {
  const response = await requestApi(
    `/schools/${schoolUuid}/notification-preferences`,
    preferencesResponseSchema,
  );
  return response.data;
}

export async function saveNotificationPreferences(
  schoolUuid: string,
  rawValues: NotificationPreferencesValues,
): Promise<NotificationPreferencesApiRow> {
  const values = notificationPreferencesSchema.parse(rawValues);
  const response = await requestApi(
    `/schools/${schoolUuid}/notification-preferences`,
    preferencesResponseSchema,
    { method: 'PUT', ...jsonRequest(values) },
  );
  return response.data;
}
