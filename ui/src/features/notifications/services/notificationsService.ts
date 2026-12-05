import type {
  NotificationCenterApiRow,
  NotificationPreferencesApiRow,
} from '@/shared/types/database';
import {
  notificationPreferencesSchema,
  type NotificationPreferencesValues,
} from '../schemas/preferences';
import * as notificationsApi from './notificationsApi';

export async function getNotificationCenter(
  schoolUuid: string,
  limit = 20,
  unreadOnly = false,
): Promise<NotificationCenterApiRow> {
  return notificationsApi.getNotificationCenter(schoolUuid, limit, unreadOnly);
}

export async function markNotificationsRead(
  schoolUuid: string,
  notificationUuid: string | null = null,
): Promise<number> {
  return notificationsApi.markNotificationsRead(schoolUuid, notificationUuid);
}

export async function getNotificationPreferences(
  schoolUuid: string,
): Promise<NotificationPreferencesApiRow> {
  return notificationsApi.getNotificationPreferences(schoolUuid);
}

export async function saveNotificationPreferences(
  schoolUuid: string,
  rawValues: NotificationPreferencesValues,
): Promise<NotificationPreferencesApiRow> {
  const values = notificationPreferencesSchema.parse(rawValues);
  return notificationsApi.saveNotificationPreferences(schoolUuid, values);
}
