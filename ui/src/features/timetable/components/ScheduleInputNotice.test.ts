import { mount, RouterLinkStub } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import type { ScheduleVersionApiRow } from '@/shared/types/database';
import ScheduleInputNotice from './ScheduleInputNotice.vue';

const legacyDraft: ScheduleVersionApiRow = {
  version_uuid: '10000000-0000-4000-8000-000000000008',
  version_number: 8,
  status: 'draft',
  revision: 7,
  seed: 20261205,
  entry_count: 2,
  created_at: '2026-12-05T00:00:00Z',
  published_at: null,
  inputs_stale: true,
  inputs_unverified: true,
};
const newerDraft: ScheduleVersionApiRow = {
  ...legacyDraft,
  version_uuid: '10000000-0000-4000-8000-000000000009',
  version_number: 9,
  inputs_unverified: false,
};

function mountNotice(version: ScheduleVersionApiRow, versions = [version], canValidate = true) {
  return mount(ScheduleInputNotice, {
    props: { version, versions, canValidate },
    global: { stubs: { RouterLink: RouterLinkStub } },
  });
}

describe('ScheduleInputNotice', () => {
  it('offers validation for legacy drafts without showing a banner', async () => {
    const wrapper = mountNotice(legacyDraft, [newerDraft, legacyDraft]);

    expect(wrapper.find('[role="status"]').exists()).toBe(false);
    expect(wrapper.text()).toContain('Read-only');
    expect(wrapper.getComponent(RouterLinkStub).props('to')).toEqual({ name: 'scheduler' });
    await wrapper.get('button').trigger('click');
    expect(wrapper.emitted('validate')).toHaveLength(1);
    await wrapper.setProps({ validating: true });
    expect(wrapper.get('button').attributes()).toHaveProperty('disabled');
  });

  it('warns when a tracked draft’s inputs changed', () => {
    const wrapper = mountNotice(newerDraft);

    expect(wrapper.get('[role="status"]').attributes('data-tone')).toBe('warning');
    expect(wrapper.text()).toContain('Scheduling inputs have changed');
  });

  it('links to a new current draft and clears the notice when it is selected', async () => {
    const currentDraft = { ...newerDraft, inputs_stale: false };
    const wrapper = mountNotice(legacyDraft, [currentDraft, legacyDraft]);

    expect(wrapper.getComponent(RouterLinkStub).props('to')).toEqual({
      name: 'timetable',
      query: { version: currentDraft.version_uuid },
    });
    await wrapper.setProps({ version: currentDraft });
    expect(wrapper.find('[role="status"]').exists()).toBe(false);
    expect(wrapper.text()).not.toContain('Read-only');
  });

  it('limits draft validation to editors and to drafts with confirmed missing revision history', () => {
    const viewer = mountNotice(legacyDraft, [legacyDraft], false);
    const olderApi = mountNotice({ ...legacyDraft, inputs_unverified: undefined });

    expect(viewer.find('button').exists()).toBe(false);
    expect(olderApi.find('button').exists()).toBe(false);
    expect(olderApi.find('[role="status"]').exists()).toBe(false);
  });
});
