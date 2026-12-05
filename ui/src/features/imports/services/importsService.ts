import type { infer as ZodInfer } from 'zod';
import type { ImportResourceType } from '../schemas/import';
import type {
  backendImportErrorSchema,
  backendImportJobSchema,
  backendImportResultSchema,
} from '../schemas/backendImports';
import * as importsApi from './importsApi';

export type ImportJobDto = ZodInfer<typeof backendImportJobSchema>;
export type ImportErrorDto = ZodInfer<typeof backendImportErrorSchema>;
export type ImportResultDto = ZodInfer<typeof backendImportResultSchema>;

export function listImportJobs(schoolUuid: string): Promise<ImportJobDto[]> {
  return importsApi.listImportJobs(schoolUuid);
}

export async function importSchoolData(input: {
  schoolUuid: string;
  schoolYearUuid: string | null;
  resourceType: ImportResourceType;
  fileName: string;
  rows: Record<string, string>[];
}): Promise<ImportResultDto> {
  return importsApi.importSchoolData(input);
}

export async function getImportErrors(
  schoolUuid: string,
  jobUuid: string,
): Promise<ImportErrorDto[]> {
  return importsApi.getImportErrors(schoolUuid, jobUuid);
}
