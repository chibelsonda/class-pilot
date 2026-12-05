import type { SchedulingProblem } from '@/engine/domain/types';

const SCHOOL = '10000000-0000-4000-8000-000000000001';
const YEAR = '10000000-0000-4000-8000-000000000002';
const TERM = '10000000-0000-4000-8000-000000000003';
const MATH = '20000000-0000-4000-8000-000000000001';
const SCIENCE = '20000000-0000-4000-8000-000000000002';
const ENGLISH = '20000000-0000-4000-8000-000000000003';
const FILIPINO = '20000000-0000-4000-8000-000000000004';
const MAPEH = '20000000-0000-4000-8000-000000000005';
const TEACHER_ONE = '30000000-0000-4000-8000-000000000001';
const TEACHER_TWO = '30000000-0000-4000-8000-000000000002';
const TEACHER_THREE = '30000000-0000-4000-8000-000000000003';
const TEACHER_FOUR = '30000000-0000-4000-8000-000000000004';
const TEACHER_FIVE = '30000000-0000-4000-8000-000000000005';
const SECTION_ONE = '40000000-0000-4000-8000-000000000001';
const SECTION_TWO = '40000000-0000-4000-8000-000000000002';
const SECTION_THREE = '40000000-0000-4000-8000-000000000003';
const SECTION_FOUR = '40000000-0000-4000-8000-000000000004';
const SECTION_FIVE = '40000000-0000-4000-8000-000000000005';
const ROOM_ONE = '50000000-0000-4000-8000-000000000001';
const LAB_ONE = '50000000-0000-4000-8000-000000000002';
const LANGUAGE_ROOM = '50000000-0000-4000-8000-000000000003';
const FILIPINO_ROOM = '50000000-0000-4000-8000-000000000004';
const ACTIVITY_HALL = '50000000-0000-4000-8000-000000000005';
const SHIFT = '55000000-0000-4000-8000-000000000001';
const ENGLISH_ASSIGNMENT = '70000000-0000-4000-8000-000000000005';
const MAPEH_ASSIGNMENT = '70000000-0000-4000-8000-000000000007';

const windows = [1, 2, 3, 4, 5].map((day) => ({
  day: day as 1 | 2 | 3 | 4 | 5,
  start_minute: 450,
  end_minute: 915,
}));

const slots = [
  [450, 510],
  [495, 555],
  [510, 570],
  [600, 660],
  [660, 720],
  [855, 915],
] as const;

function syntheticSlotUuid(day: number, index: number): string {
  return `60000000-0000-4000-8${day}00-00000000000${index + 1}`;
}

function syntheticSlotUuids(): string[] {
  return [1, 2, 3, 4, 5].flatMap((day) => slots.map((_, index) => syntheticSlotUuid(day, index)));
}

function syntheticLockedEntries(): SchedulingProblem['locked_entries'] {
  return [1, 2, 3, 4, 5].flatMap((day) => [
    {
      uuid: `90000000-0000-4000-8000-0000000000${day}1`,
      assignment_uuid: ENGLISH_ASSIGNMENT,
      meeting_index: day - 1,
      time_slot_uuid: syntheticSlotUuid(day, 1),
      room_uuid: LANGUAGE_ROOM,
      is_locked: true,
      persisted_is_locked: false,
    },
    {
      uuid: `90000000-0000-4000-8000-0000000000${day}2`,
      assignment_uuid: MAPEH_ASSIGNMENT,
      meeting_index: day - 1,
      time_slot_uuid: syntheticSlotUuid(day, 5),
      room_uuid: ACTIVITY_HALL,
      is_locked: true,
      persisted_is_locked: false,
    },
  ]);
}

export const syntheticProblem: SchedulingProblem = {
  schema_version: 1,
  school_uuid: SCHOOL,
  school_year_uuid: YEAR,
  academic_term_uuid: TERM,
  seed: 2026,
  time_limit_ms: 5_000,
  policy: {
    optimization_preset: 'balanced',
    max_consecutive_periods: 4,
    minimize_teacher_gaps_weight: 70,
    minimize_section_gaps_weight: 70,
    distribute_subjects_weight: 80,
    minimize_room_transfers_weight: 40,
    preferred_periods_weight: 60,
    reduce_consecutive_weight: 60,
    designated_rooms_weight: 50,
    balance_early_late_weight: 35,
    preserve_existing_weight: 90,
  },
  teachers: [
    {
      uuid: TEACHER_ONE,
      display_name: 'Alex Santos',
      qualified_subject_uuids: [MATH],
      availability: windows,
      preferred_availability: [windows[0]!],
      max_daily_minutes: 240,
      max_weekly_minutes: 1_200,
    },
    {
      uuid: TEACHER_TWO,
      display_name: 'Mika Reyes',
      qualified_subject_uuids: [SCIENCE],
      availability: windows,
      preferred_availability: [],
      max_daily_minutes: 240,
      max_weekly_minutes: 1_200,
    },
    {
      uuid: TEACHER_THREE,
      display_name: 'Bea Lim',
      qualified_subject_uuids: [ENGLISH],
      availability: windows,
      preferred_availability: [windows[1]!],
      max_daily_minutes: 240,
      max_weekly_minutes: 1_200,
    },
    {
      uuid: TEACHER_FOUR,
      display_name: 'Carlo Mendoza',
      qualified_subject_uuids: [FILIPINO],
      availability: windows,
      preferred_availability: [windows[2]!],
      max_daily_minutes: 240,
      max_weekly_minutes: 1_200,
    },
    {
      uuid: TEACHER_FIVE,
      display_name: 'Nina Villanueva',
      qualified_subject_uuids: [MAPEH],
      availability: windows,
      preferred_availability: [windows[3]!],
      max_daily_minutes: 240,
      max_weekly_minutes: 1_200,
    },
  ],
  rooms: [
    { uuid: ROOM_ONE, name: 'Room 201', room_type: 'regular', capacity: 45, availability: windows },
    {
      uuid: LAB_ONE,
      name: 'Science Lab',
      room_type: 'science_lab',
      capacity: 40,
      availability: windows,
    },
    {
      uuid: LANGUAGE_ROOM,
      name: 'English Room',
      room_type: 'language_room',
      capacity: 42,
      availability: windows,
    },
    {
      uuid: FILIPINO_ROOM,
      name: 'Filipino Room',
      room_type: 'filipino_room',
      capacity: 42,
      availability: windows,
    },
    {
      uuid: ACTIVITY_HALL,
      name: 'Activity Hall',
      room_type: 'activity_room',
      capacity: 60,
      availability: windows,
    },
  ],
  time_slots: [1, 2, 3, 4, 5].flatMap((day) =>
    slots.map(([start, end], index) => ({
      uuid: `60000000-0000-4000-8${day}00-00000000000${index + 1}`,
      shift_uuid: SHIFT,
      day: day as 1 | 2 | 3 | 4 | 5,
      start_minute: start,
      end_minute: end,
      is_instructional: true,
    })),
  ),
  assignments: [
    {
      uuid: '70000000-0000-4000-8000-000000000001',
      teacher_uuid: TEACHER_ONE,
      subject_uuid: MATH,
      subject_code: 'MATH7',
      subject_name: 'Mathematics 7',
      section_uuid: SECTION_ONE,
      section_resource_uuids: [SECTION_ONE],
      allowed_time_slot_uuids: syntheticSlotUuids(),
      section_name: '7 Rizal',
      student_count: 38,
      required_room_type: 'regular',
      preferred_room_uuid: ROOM_ONE,
      meetings_per_week: 4,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
    },
    {
      uuid: '70000000-0000-4000-8000-000000000002',
      teacher_uuid: TEACHER_ONE,
      subject_uuid: MATH,
      subject_code: 'MATH8',
      subject_name: 'Mathematics 8',
      section_uuid: SECTION_TWO,
      section_resource_uuids: [SECTION_TWO],
      allowed_time_slot_uuids: syntheticSlotUuids(),
      section_name: '8 Bonifacio',
      student_count: 36,
      required_room_type: 'regular',
      preferred_room_uuid: ROOM_ONE,
      meetings_per_week: 4,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
    },
    {
      uuid: '70000000-0000-4000-8000-000000000003',
      teacher_uuid: TEACHER_TWO,
      subject_uuid: SCIENCE,
      subject_code: 'SCI7',
      subject_name: 'Science 7',
      section_uuid: SECTION_ONE,
      section_resource_uuids: [SECTION_ONE],
      allowed_time_slot_uuids: syntheticSlotUuids(),
      section_name: '7 Rizal',
      student_count: 38,
      required_room_type: 'science_lab',
      preferred_room_uuid: LAB_ONE,
      meetings_per_week: 3,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
    },
    {
      uuid: '70000000-0000-4000-8000-000000000004',
      teacher_uuid: TEACHER_TWO,
      subject_uuid: SCIENCE,
      subject_code: 'SCI8',
      subject_name: 'Science 8',
      section_uuid: SECTION_TWO,
      section_resource_uuids: [SECTION_TWO],
      allowed_time_slot_uuids: syntheticSlotUuids(),
      section_name: '8 Bonifacio',
      student_count: 36,
      required_room_type: 'science_lab',
      preferred_room_uuid: LAB_ONE,
      meetings_per_week: 3,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
    },
    {
      uuid: ENGLISH_ASSIGNMENT,
      teacher_uuid: TEACHER_THREE,
      subject_uuid: ENGLISH,
      subject_code: 'ENG7',
      subject_name: 'English 7',
      section_uuid: SECTION_THREE,
      section_resource_uuids: [SECTION_THREE],
      allowed_time_slot_uuids: syntheticSlotUuids(),
      section_name: '7 Mabini',
      student_count: 40,
      required_room_type: 'language_room',
      preferred_room_uuid: LANGUAGE_ROOM,
      meetings_per_week: 5,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
    },
    {
      uuid: '70000000-0000-4000-8000-000000000006',
      teacher_uuid: TEACHER_FOUR,
      subject_uuid: FILIPINO,
      subject_code: 'FIL8',
      subject_name: 'Filipino 8',
      section_uuid: SECTION_FOUR,
      section_resource_uuids: [SECTION_FOUR],
      allowed_time_slot_uuids: syntheticSlotUuids(),
      section_name: '8 Aguinaldo',
      student_count: 39,
      required_room_type: 'filipino_room',
      preferred_room_uuid: FILIPINO_ROOM,
      meetings_per_week: 5,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
    },
    {
      uuid: MAPEH_ASSIGNMENT,
      teacher_uuid: TEACHER_FIVE,
      subject_uuid: MAPEH,
      subject_code: 'MAPEH9',
      subject_name: 'MAPEH 9',
      section_uuid: SECTION_FIVE,
      section_resource_uuids: [SECTION_FIVE],
      allowed_time_slot_uuids: syntheticSlotUuids(),
      section_name: '9 Luna',
      student_count: 44,
      required_room_type: 'activity_room',
      preferred_room_uuid: ACTIVITY_HALL,
      meetings_per_week: 5,
      meeting_duration_minutes: 60,
      consecutive_periods: 1,
    },
  ],
  locked_entries: syntheticLockedEntries(),
};
