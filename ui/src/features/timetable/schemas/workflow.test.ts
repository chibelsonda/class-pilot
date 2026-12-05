import { describe, expect, it } from 'vitest';
import { reviewDecisionSchema, scheduleEntryEditSchema } from './workflow';

describe('schedule workflow schemas', () => {
  it('requires UUID edit targets', () => {
    const result = scheduleEntryEditSchema.safeParse({ time_slot_uuid: '', room_uuid: 'room' });
    expect(result.success).toBe(false);
    expect(result.error?.flatten().fieldErrors).toMatchObject({
      time_slot_uuid: ['Select a time slot'],
      room_uuid: ['Select a room'],
    });
  });

  it('requires an actionable change-request comment', () => {
    const result = reviewDecisionSchema.safeParse({ action: 'request_changes', comment: ' ' });
    expect(result.success).toBe(false);
  });

  it('permits approval without a comment', () => {
    const result = reviewDecisionSchema.safeParse({ action: 'approve', comment: '' });
    expect(result.success).toBe(true);
  });
});
