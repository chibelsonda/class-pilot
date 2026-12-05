import type { UUID } from '@/shared/schemas/identifiers';

export interface SchedulingInputChange {
  uuid: UUID;
  school_uuid: UUID;
  academic_term_uuid: UUID;
  revision: number;
  actor_user_uuid: UUID | null;
  event_type: 'inputs_changed';
  created_at: string;
}

export function subscribeToSchedulingInputChanges(
  schoolUuid: UUID,
  academicTermUuid: UUID,
  onChange: (change: SchedulingInputChange) => void,
  onError?: (message: string) => void,
): () => void {
  void schoolUuid;
  void academicTermUuid;
  void onChange;
  onError?.('Live scheduling updates are not available in the local backend yet.');
  return () => undefined;
}
