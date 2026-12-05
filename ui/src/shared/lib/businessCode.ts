const SEPARATOR_PATTERN = /[^A-Z0-9]+/g;

/**
 * Builds a readable business reference from a user-facing name.
 *
 * This is only a UI suggestion. Database save contracts remain responsible for
 * resolving school-scoped collisions such as MATH, MATH-2, and MATH-3.
 */
export function suggestBusinessCode(value: string, maxLength = 40): string {
  const normalized = value
    .normalize('NFKD')
    .replace(/[\u0300-\u036f]/g, '')
    .toUpperCase()
    .trim()
    .replace(SEPARATOR_PATTERN, '-')
    .replace(/^-+|-+$/g, '');

  return normalized.slice(0, maxLength).replace(/-+$/g, '');
}

/** Builds a lowercase identifier for platform-owned configuration records. */
export function suggestSystemCode(value: string, maxLength = 80): string {
  return suggestBusinessCode(value, maxLength).toLowerCase().replaceAll('-', '_');
}
