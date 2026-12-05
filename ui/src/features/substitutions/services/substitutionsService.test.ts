import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ review: vi.fn(), save: vi.fn() }));

vi.mock('./substitutionsApi', () => ({
  reviewScheduleException: mocks.review,
  saveScheduleException: mocks.save,
}));

import { reviewScheduleException, saveScheduleException } from './substitutionsService';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const entryUuid = '20000000-0000-4000-8000-000000000001';
const exceptionUuid = '30000000-0000-4000-8000-000000000001';

describe('substitution service', () => {
  beforeEach(() => {
    mocks.review.mockReset().mockResolvedValue(undefined);
    mocks.save.mockReset().mockResolvedValue(undefined);
  });

  it('delegates absence review to the authorized backend API', async () => {
    await reviewScheduleException(schoolUuid, exceptionUuid, {
      decision: 'approved',
      review_note: '',
    });
    expect(mocks.review).toHaveBeenCalledWith(schoolUuid, exceptionUuid, {
      decision: 'approved',
      review_note: '',
    });
  });

  it('delegates schedule exception writes without exposing internal identifiers', async () => {
    const values = {
      occurrence_date: '2026-12-02',
      exception_type: 'cancellation' as const,
      entry_uuid: entryUuid,
      absence_uuid: '',
      substitute_teacher_uuid: '',
      replacement_room_uuid: '',
      reason: 'School activity conflict.',
    };
    await saveScheduleException(schoolUuid, values);
    expect(mocks.save).toHaveBeenCalledWith(schoolUuid, values);
  });
});
