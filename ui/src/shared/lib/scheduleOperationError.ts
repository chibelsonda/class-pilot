type ErrorField = 'code' | 'details' | 'hint' | 'message';

export type ScheduleConflictKind = 'teacher' | 'room' | 'section' | 'learning_group';

export interface ScheduleConflictMetadata {
  kind: ScheduleConflictKind;
  conflictingEntryUuid: string | null;
}

const conflictKinds: readonly ScheduleConflictKind[] = [
  'teacher',
  'room',
  'section',
  'learning_group',
];

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;

function readErrorField(error: unknown, field: ErrorField): string {
  if ((typeof error !== 'object' && typeof error !== 'function') || error === null) return '';
  const value: unknown = Reflect.get(error, field);
  return typeof value === 'string' ? value.trim() : '';
}

function mentions(text: string, ...phrases: string[]): boolean {
  return phrases.some((phrase) => text.includes(phrase));
}

function isConflictKind(value: unknown): value is ScheduleConflictKind {
  return typeof value === 'string' && conflictKinds.includes(value as ScheduleConflictKind);
}

function conflictKindFromSearchable(searchable: string): ScheduleConflictKind | null {
  if (mentions(searchable, 'learning_group', 'learning group')) return 'learning_group';
  if (mentions(searchable, 'section')) return 'section';
  if (mentions(searchable, 'teacher')) return 'teacher';
  if (mentions(searchable, 'room')) return 'room';
  return null;
}

export function scheduleConflictMetadata(error: unknown): ScheduleConflictMetadata | null {
  if (error instanceof ScheduleOperationError) {
    return error.conflict;
  }

  const details = readErrorField(error, 'details');
  if (!details.startsWith('{')) return null;

  try {
    const parsed: unknown = JSON.parse(details);
    if (typeof parsed !== 'object' || parsed === null) return null;
    const kind: unknown = Reflect.get(parsed, 'conflict_kind');
    const entryUuid: unknown = Reflect.get(parsed, 'conflicting_entry_uuid');
    if (!isConflictKind(kind)) return null;
    return {
      kind,
      conflictingEntryUuid:
        typeof entryUuid === 'string' && uuidPattern.test(entryUuid) ? entryUuid : null,
    };
  } catch {
    return null;
  }
}

export class ScheduleOperationError extends Error {
  readonly conflict: ScheduleConflictMetadata | null;

  constructor(message: string, conflict: ScheduleConflictMetadata | null) {
    super(message);
    this.name = 'ScheduleOperationError';
    this.conflict = conflict;
  }
}

export function scheduleOperationErrorMessage(error: unknown, fallback: string): string {
  const code = readErrorField(error, 'code').toUpperCase();
  const message = readErrorField(error, 'message');
  const searchable = [message, readErrorField(error, 'details'), readErrorField(error, 'hint')]
    .join(' ')
    .toLowerCase();

  if (code === '40001' || mentions(searchable, 'changed in another session')) {
    return 'Concurrent change: Someone updated this timetable first. Reload it and try again.';
  }
  if (code === '42501' || mentions(searchable, 'not authorized')) {
    return 'Permission denied: You are not allowed to change this timetable.';
  }
  if (
    mentions(
      searchable,
      'published and archived schedules are immutable',
      'schedule is read-only',
      'only draft or changes-requested schedules can be edited',
    )
  ) {
    return 'Read-only timetable: Only draft or changes-requested timetables can be edited.';
  }
  if (mentions(searchable, 'locked schedule entries cannot be moved')) {
    return 'Locked meeting: This timetable entry cannot be moved.';
  }

  if (mentions(searchable, 'teacher is unavailable for this time slot')) {
    return 'Teacher availability conflict: The teacher is not available during the selected time.';
  }
  if (mentions(searchable, 'substitute is unavailable for this meeting')) {
    return 'Teacher availability conflict: The selected substitute is not available during this meeting.';
  }
  if (mentions(searchable, 'substitute is not qualified for this subject')) {
    return 'Teacher qualification conflict: The selected substitute is not qualified to teach this subject.';
  }
  if (mentions(searchable, 'approved absence and substitute do not match this meeting')) {
    return 'Absence conflict: The approved absence or substitute does not match this meeting.';
  }
  if (mentions(searchable, 'outside the section shift')) {
    return 'Section shift conflict: The selected time is outside this section’s assigned shift.';
  }
  if (mentions(searchable, 'outside a learning-group member shift')) {
    return 'Learning-group shift conflict: The selected time is outside a member section’s shift.';
  }
  if (mentions(searchable, 'room capacity is insufficient')) {
    return 'Room capacity conflict: The selected room cannot accommodate all assigned students.';
  }
  if (mentions(searchable, 'room type does not satisfy')) {
    return 'Room type conflict: The selected room does not meet this subject’s room requirement.';
  }
  if (mentions(searchable, 'valid consecutive block')) {
    return 'Time-slot conflict: The selected time does not provide the required consecutive class duration.';
  }
  if (mentions(searchable, 'daily load limit')) {
    return 'Teacher load conflict: This change would exceed the teacher’s daily teaching limit.';
  }
  if (code === '23505' && mentions(searchable, 'open exception already exists')) {
    return 'Existing exception conflict: This meeting already has an open exception for the selected date.';
  }

  const isCollision =
    code === '23P01' ||
    mentions(searchable, 'exclusion constraint', 'conflicting key', 'schedule conflict');
  if (isCollision) {
    if (mentions(searchable, 'substitute')) {
      return 'Teacher conflict: The selected substitute already has another class during this time.';
    }
    if (mentions(searchable, 'replacement room')) {
      return 'Room conflict: The selected replacement room is already occupied during this time.';
    }
    if (mentions(searchable, 'learning_group', 'learning group')) {
      return 'Learning-group conflict: This learning group already has another class during this time.';
    }
    if (mentions(searchable, 'section')) {
      return 'Section conflict: This section already has another class during the selected time.';
    }
    if (mentions(searchable, 'teacher')) {
      return 'Teacher conflict: This teacher already has another class during the selected time.';
    }
    if (mentions(searchable, 'room')) {
      return 'Room conflict: The selected room is already occupied during this time.';
    }
    return 'Schedule conflict: Another class already uses the selected time or resource.';
  }

  if (mentions(searchable, 'select an active room and instructional time slot')) {
    return 'Selection unavailable: Choose an active room and instructional time slot.';
  }
  if (mentions(searchable, 'select two different schedule entries')) {
    return 'Choose a different meeting to swap with this entry.';
  }
  if (mentions(searchable, 'schedule entry not found', 'published meeting not found')) {
    return 'Meeting unavailable: It may have been changed or removed. Reload the timetable.';
  }

  if (error instanceof Error && message) return message;
  return fallback;
}

export function scheduleOperationError(error: unknown, fallback: string): ScheduleOperationError {
  const message = scheduleOperationErrorMessage(error, fallback);
  const parsedConflict = scheduleConflictMetadata(error);
  if (parsedConflict) return new ScheduleOperationError(message, parsedConflict);

  const code = readErrorField(error, 'code').toUpperCase();
  const searchable = [
    readErrorField(error, 'message'),
    readErrorField(error, 'details'),
    readErrorField(error, 'hint'),
  ]
    .join(' ')
    .toLowerCase();
  const isCollision =
    code === '23P01' ||
    mentions(searchable, 'exclusion constraint', 'conflicting key', 'schedule conflict');
  const kind = isCollision ? conflictKindFromSearchable(searchable) : null;
  return new ScheduleOperationError(message, kind ? { kind, conflictingEntryUuid: null } : null);
}
