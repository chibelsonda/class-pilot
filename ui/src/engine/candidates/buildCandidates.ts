import type { Candidate, Meeting, ScheduleEntry, SchedulingProblem } from '../domain/types';
import { contains, isRangeCoveredByWindows } from '../constraints/time';
import { createSeededRandom } from '../solvers/random';
import { buildTimeSlotBlocks } from './timeSlotBlocks';

export function buildCandidatesForMeeting(
  problem: SchedulingProblem,
  meeting: Meeting,
): Candidate[] {
  const teacher = problem.teachers.find((item) => item.uuid === meeting.teacher_uuid);
  if (!teacher || !teacher.qualified_subject_uuids.includes(meeting.subject_uuid)) return [];

  const random = createSeededRandom(problem.seed + meeting.meeting_index);
  const candidates: Candidate[] = [];
  const blocks = buildTimeSlotBlocks(
    problem.time_slots,
    meeting.allowed_time_slot_uuids,
    meeting.consecutive_periods,
    meeting.duration_minutes,
  );

  for (const block of blocks) {
    const range = { start_minute: block.start_minute, end_minute: block.end_minute };
    if (!teacher.availability.some((window) => window.day === block.day && contains(window, range)))
      continue;

    for (const room of problem.rooms) {
      if (room.capacity < meeting.student_count) continue;
      if (
        meeting.required_room_type &&
        room.room_type.toLocaleLowerCase() !== meeting.required_room_type.toLocaleLowerCase()
      )
        continue;
      if (!isRangeCoveredByWindows(block.day, range, room.availability)) continue;

      candidates.push({
        time_slot_uuid: block.time_slot_uuid,
        time_slot_uuids: block.time_slot_uuids,
        room_uuid: room.uuid,
        day: block.day,
        ...range,
        score: random(),
      });
    }
  }

  return candidates.sort((left, right) => left.score - right.score);
}

export function candidateMatchesEntry(candidate: Candidate, entry: ScheduleEntry): boolean {
  return (
    candidate.room_uuid === entry.room_uuid &&
    candidate.time_slot_uuid === entry.time_slot_uuid &&
    candidate.day === entry.day &&
    candidate.start_minute === entry.start_minute &&
    candidate.end_minute === entry.end_minute &&
    candidate.time_slot_uuids.length === entry.time_slot_uuids.length &&
    candidate.time_slot_uuids.every((uuid, index) => uuid === entry.time_slot_uuids[index])
  );
}
