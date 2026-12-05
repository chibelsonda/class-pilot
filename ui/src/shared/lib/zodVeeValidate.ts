import type { TypedSchema, TypedSchemaError } from 'vee-validate';
import type { z } from 'zod';

const defaultZodMessagePattern = /^(Invalid |Too small:|Too big:)/;

function fieldLabel(path: PropertyKey[]): string {
  const segment = [...path].reverse().find((value): value is string => typeof value === 'string');
  if (!segment) return 'This field';

  const words = segment
    .replace(/_uuids?$/, '')
    .replaceAll('_', ' ')
    .trim();
  return words ? `${words[0]?.toUpperCase()}${words.slice(1)}` : 'This field';
}

function readableFormMessage(issue: z.core.$ZodIssue): string {
  if (!defaultZodMessagePattern.test(issue.message)) return issue.message;

  const label = fieldLabel(issue.path);
  const lowerLabel = label.toLowerCase();

  switch (issue.code) {
    case 'invalid_type':
      if (issue.message.includes('received undefined') || issue.message.includes('received null')) {
        return `${label} is required`;
      }
      if (issue.expected === 'number') return `${label} must be a number`;
      return `${label} has an invalid value`;
    case 'invalid_value':
      return `Select a valid ${lowerLabel}`;
    case 'too_small':
      if (issue.origin === 'string') {
        return Number(issue.minimum) <= 1
          ? `${label} is required`
          : `${label} must be at least ${String(issue.minimum)} characters`;
      }
      if (issue.origin === 'array') {
        return `Select at least ${String(issue.minimum)} ${lowerLabel}`;
      }
      return `${label} must be at least ${String(issue.minimum)}`;
    case 'too_big':
      if (issue.origin === 'string') {
        return `${label} must be ${String(issue.maximum)} characters or fewer`;
      }
      if (issue.origin === 'array') {
        return `Select no more than ${String(issue.maximum)} ${lowerLabel}`;
      }
      return `${label} must be ${String(issue.maximum)} or less`;
    case 'invalid_format':
      return `Enter a valid ${lowerLabel}`;
    default:
      return `${label} has an invalid value`;
  }
}

/**
 * Small public-API-only adapter between Zod 4 and VeeValidate's typed schema contract.
 * The upstream adapter currently pins vulnerable Zod 3, so this avoids private Zod internals.
 */
export function toTypedSchema<TSchema extends z.ZodType>(
  schema: TSchema,
): TypedSchema<z.input<TSchema>, z.output<TSchema>> {
  return {
    __type: 'VVTypedSchema',
    async parse(values) {
      const result = await schema.safeParseAsync(values);
      if (result.success) return { value: result.data, errors: [] };

      const grouped = new Map<string, string[]>();
      for (const issue of result.error.issues) {
        const path = issue.path.map(String).join('.');
        grouped.set(path, [...(grouped.get(path) ?? []), readableFormMessage(issue)]);
      }
      const errors: TypedSchemaError[] = [...grouped.entries()].map(([path, messages]) => ({
        path,
        errors: messages,
      }));
      return { errors };
    },
  };
}
