import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import {
  backendSchedulingReadinessSchema,
  type BackendSchedulingReadiness,
} from '../schemas/backendReadiness';

const readinessResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendSchedulingReadinessSchema),
});

export async function getReadiness(
  schoolUuid: string,
  academicTermUuid: string,
): Promise<BackendSchedulingReadiness[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/academic-terms/${academicTermUuid}/scheduling-readiness`,
    readinessResponseSchema,
  );
  return response.data;
}
