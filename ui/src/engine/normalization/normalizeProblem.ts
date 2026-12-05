import type { Meeting, SchedulingProblem } from '../domain/types';

export function expandMeetings(problem: SchedulingProblem): Meeting[] {
  return problem.assignments.flatMap((assignment) =>
    Array.from({ length: assignment.meetings_per_week }, (_, meetingIndex) => ({
      key: `${assignment.uuid}:${meetingIndex}`,
      assignment_uuid: assignment.uuid,
      meeting_index: meetingIndex,
      teacher_uuid: assignment.teacher_uuid,
      subject_uuid: assignment.subject_uuid,
      subject_name: assignment.subject_name,
      section_uuid: assignment.section_uuid,
      section_resource_uuids: assignment.section_resource_uuids,
      allowed_time_slot_uuids: assignment.allowed_time_slot_uuids,
      section_name: assignment.section_name,
      student_count: assignment.student_count,
      required_room_type: assignment.required_room_type,
      preferred_room_uuid: assignment.preferred_room_uuid,
      duration_minutes: assignment.meeting_duration_minutes,
      consecutive_periods: assignment.consecutive_periods,
    })),
  );
}
