import type { DashboardSummaryApiRow } from '@/shared/types/database';
import * as dashboardApi from './dashboardApi';

export async function getDashboardSummary(schoolUuid: string): Promise<DashboardSummaryApiRow> {
  return dashboardApi.getDashboardSummary(schoolUuid);
}
