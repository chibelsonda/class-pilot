import { requestBlobApi } from './apiClient';

export function mediaAssetPath(schoolUuid: string, assetUuid: string): string {
  return `/schools/${schoolUuid}/media/${assetUuid}`;
}

export async function getMediaObjectUrl(path: string): Promise<string> {
  const blob = await requestBlobApi(path);
  return URL.createObjectURL(blob);
}
