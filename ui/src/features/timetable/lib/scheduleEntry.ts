export interface ScheduleEntryDisplay {
  entry_uuid: string;
  assignment_uuid: string;
  meeting_index: number;
  teacher_uuid: string;
  subject_uuid: string;
  subject_code: string;
  subject_name: string;
  target_uuid: string;
  target_name: string;
  teacher_name: string;
  room_name: string;
  room_uuid: string;
  time_slot_uuid: string;
  day_of_week: number;
  starts_at_minute: number;
  ends_at_minute: number;
  is_locked: boolean;
}
