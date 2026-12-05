import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import { dashboardSummarySchema, type DashboardSummaryDto } from '../schemas/dashboardSummary';

const dashboardSummaryResponseSchema = z.object({
  success: z.literal(true),
  data: dashboardSummarySchema,
});

export async function getDashboardSummary(schoolUuid: string): Promise<DashboardSummaryDto> {
  const response = await requestApi(
    `/schools/${schoolUuid}/dashboard`,
    dashboardSummaryResponseSchema,
  );
  return response.data;
}
