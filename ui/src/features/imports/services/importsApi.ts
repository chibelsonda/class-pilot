import { z } from 'zod';
import { requestApi } from '@/shared/lib/apiClient';
import type { ImportErrorDto, ImportJobDto, ImportResultDto } from './importsService';
import { importResourceTypeSchema, type ImportResourceType } from '../schemas/import';
import {
  backendImportErrorSchema,
  backendImportJobSchema,
  backendImportResultSchema,
} from '../schemas/backendImports';

const listJobsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendImportJobSchema),
});
const listErrorsResponseSchema = z.object({
  success: z.literal(true),
  data: z.array(backendImportErrorSchema),
});
const resultResponseSchema = z.object({
  success: z.literal(true),
  data: backendImportResultSchema,
});

function jsonRequest(body: object): RequestInit {
  return { headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

export async function listImportJobs(schoolUuid: string): Promise<ImportJobDto[]> {
  const response = await requestApi(`/schools/${schoolUuid}/imports`, listJobsResponseSchema);
  return response.data;
}

export async function importSchoolData(input: {
  schoolUuid: string;
  schoolYearUuid: string | null;
  resourceType: ImportResourceType;
  fileName: string;
  rows: Record<string, string>[];
}): Promise<ImportResultDto> {
  const resourceType = importResourceTypeSchema.parse(input.resourceType);
  const response = await requestApi(`/schools/${input.schoolUuid}/imports`, resultResponseSchema, {
    method: 'POST',
    ...jsonRequest({
      school_year_uuid: input.schoolYearUuid,
      resource_type: resourceType,
      file_name: input.fileName,
      rows: input.rows,
    }),
  });
  return response.data;
}

export async function getImportErrors(
  schoolUuid: string,
  jobUuid: string,
): Promise<ImportErrorDto[]> {
  const response = await requestApi(
    `/schools/${schoolUuid}/imports/${jobUuid}/errors`,
    listErrorsResponseSchema,
  );
  return response.data;
}
