import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({ requestApi: vi.fn() }));

vi.mock('@/shared/lib/apiClient', () => ({
  requestApi: mocks.requestApi,
}));

import { getTeacherLoadPolicy, listAvailability, saveAssignment } from './schedulingDetailsApi';

describe('backend scheduling details API', () => {
  beforeEach(() => mocks.requestApi.mockReset());

  it('lists availability through the term UUID route', async () => {
    mocks.requestApi.mockResolvedValue({ success: true, data: [] });

    await expect(
      listAvailability(
        '10000000-0000-4000-8000-000000000001',
        '10000000-0000-4000-8000-000000000003',
      ),
    ).resolves.toEqual([]);

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/academic-terms/10000000-0000-4000-8000-000000000003/teacher-availability',
      expect.anything(),
    );
  });

  it('posts an assignment with public UUID references', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: { uuid: '60000000-0000-4000-8000-000000000001' },
    });

    await saveAssignment({
      schoolUuid: '10000000-0000-4000-8000-000000000001',
      academicTermUuid: '10000000-0000-4000-8000-000000000003',
      assignmentUuid: null,
      teacherUuid: '30000000-0000-4000-8000-000000000001',
      subjectUuid: '20000000-0000-4000-8000-000000000001',
      targetType: 'section',
      targetUuid: '40000000-0000-4000-8000-000000000001',
      meetingsPerWeek: 4,
      meetingDurationMinutes: 45,
      requiredInstructionalMinutes: 180,
      consecutivePeriods: 1,
      requiredRoomType: '',
      preferredRoomUuid: null,
      isLocked: false,
    });

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/academic-terms/10000000-0000-4000-8000-000000000003/teaching-assignments',
      expect.anything(),
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('loads the reviewed teacher workload policy', async () => {
    mocks.requestApi.mockResolvedValue({
      success: true,
      data: {
        policy_uuid: '70000000-0000-4000-8000-000000000001',
        code: 'deped_do_005_2024',
        title: 'DepEd workload policy',
        policy_applies: true,
        ordinary_daily_minutes: 360,
        ordinary_weekly_minutes: 1800,
        overload_daily_ceiling_minutes: 480,
        overload_weekly_ceiling_minutes: 2400,
        workday_minutes: 480,
        class_advising_daily_minutes: 60,
        source_reference: 'DO 005, s. 2024',
        source_url: 'https://www.deped.gov.ph/',
        implementation_source_url: 'https://www.deped.gov.ph/',
        reviewed_on: '2026-01-01',
        effective_from: '2026-06-08',
      },
    });

    await getTeacherLoadPolicy('10000000-0000-4000-8000-000000000001');

    expect(mocks.requestApi).toHaveBeenCalledWith(
      '/schools/10000000-0000-4000-8000-000000000001/teacher-load-policy',
      expect.anything(),
    );
  });
});
