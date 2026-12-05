import { QueryClient } from '@tanstack/vue-query';
import { describe, expect, it } from 'vitest';
import { invalidateSchedulingQueries, isSchedulingQueryForContext } from './schedulingQuerySync';

const schoolUuid = '10000000-0000-4000-8000-000000000001';
const termUuid = '20000000-0000-4000-8000-000000000001';

describe('scheduling query synchronization', () => {
  it('matches scheduling data only inside the active UUID context', () => {
    expect(
      isSchedulingQueryForContext(
        ['teaching-assignments', schoolUuid, termUuid],
        schoolUuid,
        termUuid,
      ),
    ).toBe(true);
    expect(
      isSchedulingQueryForContext(
        ['teaching-assignments', '10000000-0000-4000-8000-000000000099', termUuid],
        schoolUuid,
        '20000000-0000-4000-8000-000000000099',
      ),
    ).toBe(false);
    expect(
      isSchedulingQueryForContext(['billing-requests', schoolUuid], schoolUuid, termUuid),
    ).toBe(false);
  });

  it('invalidates relevant cached data without touching unrelated features', async () => {
    const client = new QueryClient();
    const assignmentsKey = ['teaching-assignments', schoolUuid, termUuid] as const;
    const billingKey = ['billing-requests', schoolUuid] as const;
    client.setQueryData(assignmentsKey, []);
    client.setQueryData(billingKey, []);

    await invalidateSchedulingQueries(client, schoolUuid, termUuid);

    expect(client.getQueryState(assignmentsKey)?.isInvalidated).toBe(true);
    expect(client.getQueryState(billingKey)?.isInvalidated).toBe(false);
    client.clear();
  });
});
