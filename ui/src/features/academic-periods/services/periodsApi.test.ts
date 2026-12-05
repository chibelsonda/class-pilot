import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({
  requestApi: mocks.requestApi,
}));

import {
  applyDepedCalendarSetup,
  archiveAcademicTerm,
  listAcademicTerms,
  listSchoolYears,
  saveAcademicTerm,
  saveSchoolYear,
} from './periodsApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const schoolYearUuid = '20000000-0000-4000-8000-000000000001';
const termUuid = '30000000-0000-4000-8000-000000000001';

describe('backend academic-period API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists school years through the tenant route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await expect(listSchoolYears(schoolUuid)).resolves.toEqual([]);

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/school-years`,
      expect.anything(),
    );
  });

  it('lists terms with the school-year UUID in the query', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await listAcademicTerms(schoolUuid, schoolYearUuid);

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/academic-terms?school_year_uuid=${schoolYearUuid}`,
      expect.anything(),
    );
  });

  it('uses a POST route for new school years', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        uuid: schoolYearUuid,
        school_uuid: schoolUuid,
        name: 'SY 2026–2027',
        starts_on: '2026-06-08',
        ends_on: '2027-04-08',
        is_active: true,
        archived_at: null,
      },
    });

    await saveSchoolYear({
      schoolUuid,
      schoolYearUuid: null,
      name: 'SY 2026–2027',
      startsOn: '2026-06-08',
      endsOn: '2027-04-08',
      isActive: true,
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/school-years`,
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('uses UUID routes and ISO dates for term updates', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        uuid: termUuid,
        school_uuid: schoolUuid,
        school_year_uuid: schoolYearUuid,
        name: 'First Term',
        sequence: 1,
        starts_on: '2026-06-08',
        ends_on: '2026-09-25',
        is_active: true,
        archived_at: null,
      },
    });

    await saveAcademicTerm({
      schoolUuid,
      schoolYearUuid,
      academicTermUuid: termUuid,
      name: 'First Term',
      sequence: 1,
      startsOn: '2026-06-08',
      endsOn: '2026-09-25',
      isActive: true,
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/academic-terms/${termUuid}`,
      expect.anything(),
      expect.objectContaining({
        method: 'PUT',
        body: JSON.stringify({
          school_year_uuid: schoolYearUuid,
          name: 'First Term',
          sequence: 1,
          starts_on: '2026-06-08',
          ends_on: '2026-09-25',
          is_active: true,
        }),
      }),
    );
  });

  it('archives a term through its public UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true });

    await archiveAcademicTerm(schoolUuid, termUuid);

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/academic-terms/${termUuid}`,
      expect.anything(),
      { method: 'DELETE' },
    );
  });

  it('posts reviewed calendar dates through the backend boundary', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        school_year_uuid: schoolYearUuid,
        school_year_starts_on: '2026-06-08',
        school_year_ends_on: '2027-04-08',
        academic_term_count: 3,
      },
    });

    await applyDepedCalendarSetup({
      schoolUuid,
      schoolYearUuid,
      term1EndsOn: '2026-09-25',
      term2EndsOn: '2027-01-08',
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/school-years/${schoolYearUuid}/deped-calendar`,
      expect.anything(),
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({
          term_1_ends_on: '2026-09-25',
          term_2_ends_on: '2027-01-08',
        }),
      }),
    );
  });
});
