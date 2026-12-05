import { mount } from '@vue/test-utils';
import { afterEach, describe, expect, it } from 'vitest';
import {
  navigationProgress,
  resetNavigationProgress,
  startNavigationProgress,
} from '@/app/router/navigationProgress';
import RouteLoadingBar from './RouteLoadingBar.vue';

describe('RouteLoadingBar', () => {
  afterEach(() => resetNavigationProgress());

  it('renders an accessible indeterminate bar flush below its header container', async () => {
    const wrapper = mount(RouteLoadingBar);
    expect(wrapper.find('[role="progressbar"]').exists()).toBe(false);

    startNavigationProgress();
    await wrapper.vm.$nextTick();

    const progressbar = wrapper.get('[role="progressbar"]');
    expect(progressbar.attributes('aria-label')).toBe('Loading page');
    expect(progressbar.classes()).toContain('top-full');
    expect(progressbar.get('span').classes()).toContain('is-loading');
    expect(navigationProgress.visible.value).toBe(true);
  });
});
