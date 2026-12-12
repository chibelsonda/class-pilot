import { describe, expect, it } from 'vitest';
import { z } from 'zod';
import { toTypedSchema } from './zodVeeValidate';

describe('toTypedSchema', () => {
  it('translates default Zod diagnostics into readable form messages', async () => {
    const schema = z.object({
      display_name: z.string().min(2),
      quantity: z.coerce.number().min(1).max(10),
      category: z.preprocess((value) => value, z.enum(['primary', 'secondary'])),
      note: z.string().max(3),
    });

    const result = await toTypedSchema(schema).parse({
      display_name: '',
      quantity: 0,
      category: '',
      note: 'long',
    });

    expect(result.errors).toEqual([
      { path: 'display_name', errors: ['Display name must be at least 2 characters'] },
      { path: 'quantity', errors: ['Quantity must be at least 1'] },
      { path: 'category', errors: ['Select a valid category'] },
      { path: 'note', errors: ['Note must be 3 characters or fewer'] },
    ]);
  });

  it('uses required and numeric messages for invalid input types', async () => {
    const schema = z.object({
      name: z.preprocess((value) => value, z.string()),
      sequence: z.preprocess((value) => value, z.number()),
    });

    const result = await toTypedSchema(schema).parse({ name: undefined, sequence: 'not-a-number' });

    expect(result.errors).toEqual([
      { path: 'name', errors: ['Name is required'] },
      { path: 'sequence', errors: ['Sequence must be a number'] },
    ]);
  });

  it('preserves messages intentionally supplied by a form schema', async () => {
    const schema = z.object({
      name: z.string().min(2, 'Enter the school name'),
    });

    const result = await toTypedSchema(schema).parse({ name: '' });

    expect(result.errors).toEqual([{ path: 'name', errors: ['Enter the school name'] }]);
  });

  it('translates default email, date, and UUID format diagnostics', async () => {
    const schema = z.object({
      contact_email: z.string().email(),
      occurrence_date: z.string().date(),
      resource_uuid: z.string().uuid(),
    });

    const result = await toTypedSchema(schema).parse({
      contact_email: 'invalid',
      occurrence_date: 'tomorrow',
      resource_uuid: 'resource-1',
    });

    expect(result.errors).toEqual([
      { path: 'contact_email', errors: ['Enter a valid contact email'] },
      { path: 'occurrence_date', errors: ['Enter a valid occurrence date'] },
      { path: 'resource_uuid', errors: ['Enter a valid resource'] },
    ]);
  });
});
