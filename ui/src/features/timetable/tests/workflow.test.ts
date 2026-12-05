import { describe, expect, it } from 'vitest';
import { reviewDecisionSchema, scheduleEntrySwapSchema } from '../schemas/workflow';

describe('timetable workflow schemas', () => {
  it('requires a valid second entry UUID for a swap', () => {
    expect(scheduleEntrySwapSchema.safeParse({ second_entry_uuid: '' }).success).toBe(false);
    expect(
      scheduleEntrySwapSchema.safeParse({
        second_entry_uuid: '10000000-0000-4000-8000-000000000001',
      }).success,
    ).toBe(true);
  });

  it('requires an actionable comment when requesting changes', () => {
    const result = reviewDecisionSchema.safeParse({ action: 'request_changes', comment: '  ' });
    expect(result.success).toBe(false);
  });
});
