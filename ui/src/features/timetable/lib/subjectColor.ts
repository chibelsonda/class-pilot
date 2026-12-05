import {
  DEFAULT_SUBJECT_COLOR,
  SUBJECT_COLOR_PALETTE,
  normalizeSubjectColor,
} from '@/shared/academic-catalog/subjectColors';

const HEX_COLOR_PATTERN = /^#[0-9A-F]{6}$/;

export function safeSubjectColor(color: string | null | undefined): string {
  if (!color) return DEFAULT_SUBJECT_COLOR;
  const normalized = normalizeSubjectColor(color);
  return HEX_COLOR_PATTERN.test(normalized) ? normalized : DEFAULT_SUBJECT_COLOR;
}

export function fallbackSubjectColor(subjectUuid: string): string {
  let hash = 0;
  for (const character of subjectUuid) hash = (hash * 31 + character.charCodeAt(0)) >>> 0;
  return SUBJECT_COLOR_PALETTE[hash % SUBJECT_COLOR_PALETTE.length] ?? DEFAULT_SUBJECT_COLOR;
}

export function subjectColorFor(
  subjectUuid: string,
  colorBySubjectUuid: ReadonlyMap<string, string>,
): string {
  const savedColor = colorBySubjectUuid.get(subjectUuid);
  return savedColor ? safeSubjectColor(savedColor) : fallbackSubjectColor(subjectUuid);
}
