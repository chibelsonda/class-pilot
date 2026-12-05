import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import { listPublishedEntriesForDate, reviewTeacherAbsence } from './substitutionsApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const absenceUuid = '20000000-0000-4000-8000-000000000001';

describe('backend substitutions API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('reads date-scoped published entries through the school UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await expect(listPublishedEntriesForDate(schoolUuid, '2027-01-10')).resolves.toEqual([]);
    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/substitutions/entries?occurrence_date=2027-01-10`,
      expect.anything(),
    );
  });

  it('validates and submits an absence review without internal identifiers', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        absence_uuid: absenceUuid,
        status: 'approved',
        reviewed_at: '2027-01-01T00:00:00Z',
      },
    });

    await reviewTeacherAbsence(schoolUuid, absenceUuid, {
      decision: 'approved',
      review_note: '',
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/substitutions/absences/${absenceUuid}/review`,
      expect.anything(),
      expect.objectContaining({ method: 'PUT' }),
    );
  });
});
