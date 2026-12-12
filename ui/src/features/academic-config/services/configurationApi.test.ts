import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({ requestApi: mocks.requestApi }));

import {
  listConfigurations,
  listCurriculumRequirements,
  saveConfiguration,
  saveCurriculumRequirement,
} from './configurationApi';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const schoolYearUuid = '20000000-0000-4000-8000-000000000001';
const versionUuid = '30000000-0000-4000-8000-000000000001';
const subjectUuid = '40000000-0000-4000-8000-000000000001';
const gradeLevelUuid = '50000000-0000-4000-8000-000000000001';

describe('backend academic-configuration API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists grade levels and learning groups on tenant UUID routes', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });
    const context = { schoolUuid, schoolYearUuid, academicTermUuid: null };

    await expect(listConfigurations('grade-levels', context)).resolves.toEqual([]);
    await expect(listConfigurations('learning-groups', context)).resolves.toEqual([]);

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/grade-levels`,
      expect.anything(),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/school-years/${schoolYearUuid}/learning-groups`,
      expect.anything(),
    );
  });

  it('validates and sends UUID-only curriculum and requirement mutations', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: { uuid: versionUuid } });

    await saveConfiguration({ schoolUuid, schoolYearUuid, academicTermUuid: null }, null, {
      kind: 'grade-levels',
      grade_number: 7,
      label: 'Grade 7',
      effective_from: null,
      effective_to: null,
    });
    await saveCurriculumRequirement(schoolUuid, versionUuid, null, {
      subject_uuid: subjectUuid,
      grade_level_uuid: gradeLevelUuid,
      required_instructional_minutes: 240,
      meetings_per_week: 5,
      meeting_duration_minutes: 45,
      consecutive_periods: 1,
      required_room_type: '',
    });
    await listCurriculumRequirements(schoolUuid, versionUuid);

    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      1,
      `/schools/${schoolUuid}/grade-levels`,
      expect.anything(),
      expect.objectContaining({ method: 'PUT' }),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      2,
      `/schools/${schoolUuid}/curriculum-requirements`,
      expect.anything(),
      expect.objectContaining({ method: 'PUT' }),
    );
    expect(mocks.requestApi).toHaveBeenNthCalledWith(
      3,
      `/schools/${schoolUuid}/curriculum-requirements?version_uuid=${versionUuid}`,
      expect.anything(),
    );
  });
});
