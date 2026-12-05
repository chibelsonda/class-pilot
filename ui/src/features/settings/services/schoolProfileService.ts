import { schoolProfileSchema, type SchoolProfileValues } from '../schemas/schoolProfile';
import * as schoolProfileApi from './schoolProfileApi';
import { mediaAssetPath } from '@/shared/lib/mediaApi';

export type SchoolProfileDto = Awaited<ReturnType<typeof schoolProfileApi.getSchoolProfile>>;

export async function getSchoolProfile(schoolUuid: string): Promise<SchoolProfileDto> {
  return schoolProfileApi.getSchoolProfile(schoolUuid);
}

export async function saveSchoolProfile(
  schoolUuid: string,
  rawValues: SchoolProfileValues,
): Promise<void> {
  const values = schoolProfileSchema.parse(rawValues);
  await schoolProfileApi.saveSchoolProfile(schoolUuid, values);
}

export function schoolLogoUrl(schoolUuid: string, assetUuid: string | null): string | null {
  return assetUuid ? mediaAssetPath(schoolUuid, assetUuid) : null;
}

export function uploadSchoolLogo(schoolUuid: string, file: File): Promise<string> {
  return schoolProfileApi.uploadSchoolLogo(schoolUuid, file);
}

export function removeSchoolLogo(schoolUuid: string): Promise<void> {
  return schoolProfileApi.removeSchoolLogo(schoolUuid);
}
