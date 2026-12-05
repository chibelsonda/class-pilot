import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  getSchedulingProblem,
  getScheduleEntries,
  getScheduleEntryEditOptions,
  listScheduleVersions,
  saveGeneratedSchedule,
} from './scheduleApi';
import { backendScheduleVersionSchema } from '../schemas/backendSchedules';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '10000000-0000-4000-8000-000000000003';
const versionUuid = '60000000-0000-4000-8000-000000000001';
const entryUuid = '70000000-0000-4000-8000-000000000001';

describe('backend schedule API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists versions and entries through UUID routes', async () => {
    mocks.requestApi
      .mockResolvedValueOnce({
        success: true,
        data: [
          {
            version_uuid: versionUuid,
            version_number: 1,
            status: 'draft',
            revision: 1,
            seed: 2026,
            entry_count: 0,
            created_at: '2026-12-04T00:00:00.000Z',
          },
        ],
      })
      .mockResolvedValueOnce({ success: true, data: [] });

    const versions = await listScheduleVersions(schoolUuid, termUuid);
    expect(versions).toEqual([expect.objectContaining({ version_uuid: versionUuid })]);
    expect(
      backendScheduleVersionSchema.parse({
        ...versions[0],
        published_at: undefined,
      }).published_at,
    ).toBeNull();
    await expect(getScheduleEntries(schoolUuid, versionUuid)).resolves.toEqual([]);

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/academic-terms/${termUuid}/schedule-versions`,
      expect.anything(),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/entries`,
      expect.anything(),
    );
  });

  it('loads edit options without exposing internal identifiers', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: { time_slots: [], rooms: [] } });

    await getScheduleEntryEditOptions(schoolUuid, versionUuid, entryUuid);

    expect(mocks.requestApi).toHaveBeenCalledWith(
      `/schools/${schoolUuid}/schedule-versions/${versionUuid}/entries/${entryUuid}/edit-options`,
      expect.anything(),
    );
  });

  it('loads and saves the UUID-only browser generation contract', async () => {
    const problem = {
      schema_version: 1,
      school_uuid: schoolUuid,
      school_year_uuid: '10000000-0000-4000-8000-000000000002',
      academic_term_uuid: termUuid,
      seed: 2026,
      time_limit_ms: 15000,
      policy: {
        optimization_preset: 'balanced',
        max_consecutive_periods: 4,
        minimize_teacher_gaps_weight: 70,
        minimize_section_gaps_weight: 70,
        distribute_subjects_weight: 80,
        minimize_room_transfers_weight: 40,
        preferred_periods_weight: 60,
        reduce_consecutive_weight: 60,
        designated_rooms_weight: 50,
        balance_early_late_weight: 35,
        preserve_existing_weight: 90,
      },
      teachers: [],
      rooms: [],
      time_slots: [],
      assignments: [],
      locked_entries: [],
    };
    const version = {
      version_uuid: versionUuid,
      version_number: 1,
      status: 'draft',
      revision: 1,
      entry_count: 0,
      created_at: '2026-12-04T00:00:00.000Z',
    };
    mocks.requestApi
      .mockResolvedValueOnce({ success: true, data: problem })
      .mockResolvedValueOnce({ success: true, data: version });

    await expect(getSchedulingProblem(schoolUuid, termUuid, 2026, 15000)).resolves.toEqual(problem);
    await expect(
      saveGeneratedSchedule(schoolUuid, termUuid, 2026, '80000000-0000-4000-8000-000000000001', []),
    ).resolves.toEqual(version);

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/academic-terms/${termUuid}/browser-draft`,
      expect.anything(),
      expect.objectContaining({
        method: 'POST',
        body: JSON.stringify({
          idempotency_key: '80000000-0000-4000-8000-000000000001',
          expected_meeting_count: 0,
          seed: 2026,
          entries: [],
        }),
      }),
    );
  });
});
