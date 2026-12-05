export const SUPPORTED_MEETING_DURATIONS = [45, 60] as const;

export function isSupportedMeetingDuration(value: number): boolean {
  return value === 45 || value === 60;
}

export const SUPPORTED_MEETING_DURATION_MESSAGE = 'Meeting duration must be 45 or 60 minutes';
