import type { QueryClient, QueryKey } from '@tanstack/vue-query';
import type { UUID } from '@/shared/schemas/identifiers';

const schedulingQueryRoots = new Set([
  'academic-configurations',
  'academic-periods',
  'academic-resources',
  'configuration-grade-level-options',
  'configuration-section-options',
  'configuration-subject-options',
  'curriculum-requirements',
  'dashboard-summary',
  'departments',
  'my-teacher-availability',
  'resource-department-options',
  'schedule-shifts',
  'schedule-generation-jobs',
  'schedule-time-slots',
  'schedule-versions',
  'scheduling-learning-group-options',
  'scheduling-policies',
  'scheduling-readiness',
  'scheduling-room-options',
  'scheduling-section-options',
  'scheduling-subject-options',
  'scheduling-teacher-options',
  'subject-display-colors',
  'teacher-load-policy',
  'teacher-portal-context',
  'teacher-specializations',
  'teacher-availability',
  'teachers',
  'teaching-assignments',
]);

export function isSchedulingQueryForContext(
  queryKey: QueryKey,
  schoolUuid: UUID,
  academicTermUuid: UUID,
): boolean {
  const root = queryKey[0];
  if (typeof root !== 'string' || !schedulingQueryRoots.has(root)) return false;
  return queryKey.some((value) => value === schoolUuid || value === academicTermUuid);
}

export function invalidateSchedulingQueries(
  queryClient: QueryClient,
  schoolUuid: UUID,
  academicTermUuid: UUID,
): Promise<void> {
  return queryClient.invalidateQueries({
    predicate: (query) => isSchedulingQueryForContext(query.queryKey, schoolUuid, academicTermUuid),
  });
}
