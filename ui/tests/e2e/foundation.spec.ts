import { expect, test } from '@playwright/test';

test('generates and displays the synthetic schedule', async ({ page }) => {
  await page.goto('/scheduler');
  await page.getByRole('button', { name: 'Settings' }).click();
  await expect(page.getByRole('heading', { name: 'Generation settings' })).toBeVisible();
  await page.getByLabel('Time limit (milliseconds)').fill('500');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(page.getByText('Use at least one second')).toBeVisible();
  await expect(page.getByLabel('Time limit (milliseconds)')).toHaveAttribute(
    'aria-invalid',
    'true',
  );
  await page.getByRole('button', { name: 'Cancel' }).click();

  await page.getByRole('button', { name: 'Run test fixture' }).click();
  await expect(page.locator('span').filter({ hasText: /^feasible$/ })).toBeVisible();
  await page.getByRole('link', { name: 'Master timetable' }).click();
  await expect(page.getByText('MATH7', { exact: true }).first()).toBeVisible();
  await expect(page.getByText('ENG7', { exact: true }).first()).toBeVisible();
  await expect(page.getByText('FIL8', { exact: true }).first()).toBeVisible();
  await expect(page.getByText('MAPEH9', { exact: true }).first()).toBeVisible();
  await expect(page.getByText('Unsaved fixture')).toBeVisible();

  for (const subject of ['ENG7', 'FIL8', 'MAPEH9']) {
    await expect(page.locator('article').filter({ hasText: subject })).toHaveCount(5);
    for (const day of ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday']) {
      await expect(
        page
          .getByRole('gridcell', { name: `${day} schedule` })
          .locator('article')
          .filter({ hasText: subject }),
      ).toHaveCount(1);
    }
  }

  const grid = page.getByRole('grid', { name: /Weekly master timetable/ });
  const dayHeading = grid.getByRole('columnheader', { name: 'Monday' });
  const timeAxis = grid.getByRole('rowheader', { name: 'Time scale' });
  const timeLabel = timeAxis.locator('span').first();
  const guide = grid.locator('.timetable-timeline-guides > span').first();
  const card = grid.getByRole('article').first();
  const lightCardFill = await card.evaluate((element) => getComputedStyle(element).backgroundColor);

  await page.getByRole('button', { name: 'Use dark theme' }).click();
  await expect(dayHeading).toHaveCSS('background-color', 'rgb(32, 32, 32)');
  await expect(dayHeading).toHaveCSS('color', 'rgb(250, 250, 250)');
  await expect(timeAxis).toHaveCSS('background-color', 'rgb(32, 32, 32)');
  await expect(timeLabel).toHaveCSS('color', 'rgb(212, 212, 212)');
  await expect(guide).toHaveCSS('border-top-color', 'rgb(48, 48, 48)');
  await expect(card).not.toHaveCSS('background-color', lightCardFill);
  await expect(page.locator('html')).toHaveCSS('background-color', 'rgb(13, 13, 13)');

  const minimumCardContrast = await grid.getByRole('article').evaluateAll((cards) => {
    const canvas = document.createElement('canvas');
    canvas.width = canvas.height = 1;
    const drawing = canvas.getContext('2d', { willReadFrequently: true });
    if (!drawing) throw new Error('Could not measure schedule card colors.');

    const luminance = (color: string): number => {
      drawing.fillStyle = color;
      drawing.fillRect(0, 0, 1, 1);
      const channels = drawing.getImageData(0, 0, 1, 1).data;
      return [0.2126, 0.7152, 0.0722].reduce((sum, weight, index) => {
        const srgb = (channels[index] ?? 0) / 255;
        return sum + weight * (srgb <= 0.04045 ? srgb / 12.92 : ((srgb + 0.055) / 1.055) ** 2.4);
      }, 0);
    };

    return Math.min(
      ...cards.map((entry) => {
        const details = entry.querySelector('[data-test="schedule-entry-teacher-details"]');
        if (!details) throw new Error('Expected schedule entry details.');
        const foreground = luminance(getComputedStyle(details).color);
        const background = luminance(getComputedStyle(entry).backgroundColor);
        return (
          (Math.max(foreground, background) + 0.05) / (Math.min(foreground, background) + 0.05)
        );
      }),
    );
  });
  expect(minimumCardContrast).toBeGreaterThanOrEqual(4.5);

  const detailsTrigger = card.getByRole('button', { name: /View details for/ });
  await detailsTrigger.focus();
  await page.keyboard.press('Enter');
  const details = page.getByRole('dialog', { name: /schedule details/ });
  await expect(details).toBeFocused();
  await expect(details).toHaveCSS('background-color', 'rgb(23, 23, 23)');
  await page.keyboard.press('Escape');
  await expect(details).toBeHidden();
  await expect(detailsTrigger).toBeFocused();

  await page.getByRole('button', { name: 'Use light theme' }).click();
  await expect(dayHeading).toHaveCSS('background-color', 'rgb(248, 250, 252)');
  await expect(card).toHaveCSS('background-color', lightCardFill);
});

test('keeps critical keyboard, drawer, and validation semantics connected', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.goto('/scheduler');

  const skipLink = page.getByRole('link', { name: 'Skip to content' });
  await skipLink.focus();
  await expect(skipLink).toBeFocused();
  await page.keyboard.press('Enter');
  await expect(page.locator('#main-content')).toBeFocused();

  const navigation = page.getByLabel('Application navigation');
  await expect(navigation).toHaveAttribute('aria-hidden', 'true');
  await expect(navigation).toHaveAttribute('inert', '');

  const navigationTrigger = page.getByRole('button', { name: 'Open navigation' });
  await navigationTrigger.click();
  await expect(navigation).toHaveAttribute('role', 'dialog');
  await expect(navigation).toHaveAttribute('aria-modal', 'true');
  await expect(navigation.getByRole('button', { name: 'Close navigation' })).toBeFocused();

  await page.keyboard.press('Escape');
  await expect(navigation).toHaveAttribute('aria-hidden', 'true');
  await expect(navigationTrigger).toBeFocused();

  await page.getByRole('button', { name: 'Settings' }).click();
  const settingsDialog = page.getByRole('dialog', { name: 'Generation settings' });
  await expect(settingsDialog).toHaveAttribute('aria-describedby', /.+/);
  const descriptionId = await settingsDialog.getAttribute('aria-describedby');
  expect(descriptionId).not.toBeNull();
  await expect(page.locator(`#${descriptionId ?? ''}`)).toHaveText(
    'These settings affect only the next solver run.',
  );

  const timeLimit = page.getByLabel('Time limit (milliseconds)');
  await timeLimit.fill('500');
  await page.getByRole('button', { name: 'Save', exact: true }).click();
  await expect(timeLimit).toHaveAttribute('aria-invalid', 'true');
  await expect(timeLimit).toHaveAttribute('aria-describedby', 'generation-time-limit-error');
  await expect(page.locator('#generation-time-limit-error')).toHaveText('Use at least one second');
});

test('uses automatic search fields without submit buttons', async ({ page }) => {
  const searches = [
    { path: '/teachers', name: 'Search teachers' },
    { path: '/departments', name: 'Search Departments' },
    { path: '/subjects', name: 'Search Subjects' },
    { path: '/sections', name: 'Search Sections' },
    { path: '/rooms', name: 'Search Classrooms' },
  ];

  for (const search of searches) {
    await page.goto(search.path);
    const input = page.getByRole('searchbox', { name: search.name });

    await expect(input).toBeVisible();
    await expect(input).toHaveAttribute('autocomplete', 'off');
    await expect(page.getByRole('button', { name: 'Search', exact: true })).toHaveCount(0);
  }
});

test('keeps application typography and layout responsive', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  const viewports = [
    { width: 320, height: 568 },
    { width: 375, height: 812 },
    { width: 768, height: 1024 },
    { width: 1440, height: 900 },
    { width: 3840, height: 2160 },
  ];

  for (const viewport of viewports) {
    await page.setViewportSize(viewport);
    await page.goto('/members');
    await expect(page.getByRole('heading', { name: 'Members and invitations' })).toBeVisible();

    const layout = await page.evaluate(() => {
      const heading = document.querySelector<HTMLElement>('#main-content h1');
      const main = document.querySelector<HTMLElement>('#main-content');
      const content = document.querySelector<HTMLElement>('[data-layout-content]');
      const header = document.querySelector<HTMLElement>('[data-layout-header]');
      const navigationLink = document.querySelector<HTMLElement>(
        'nav[aria-label="Primary navigation"] a',
      );
      const mutedText = document.querySelector<HTMLElement>('.text-slate-500');
      const description = heading?.nextElementSibling;
      if (
        !(description instanceof HTMLElement) ||
        !heading ||
        !main ||
        !content ||
        !header ||
        !navigationLink ||
        !mutedText
      ) {
        throw new Error('Expected application layout elements.');
      }

      const mainStyle = window.getComputedStyle(main);
      const navigationStyle = window.getComputedStyle(navigationLink);

      return {
        clientWidth: document.documentElement.clientWidth,
        scrollWidth: document.documentElement.scrollWidth,
        descriptionColor: window.getComputedStyle(description).color,
        titleColor: window.getComputedStyle(heading).color,
        titleSize: Number.parseFloat(window.getComputedStyle(heading).fontSize),
        titleWeight: window.getComputedStyle(heading).fontWeight,
        contentWidth: content.getBoundingClientRect().width,
        contentWidthPolicy: content.dataset.contentWidth,
        headerWidth: header.getBoundingClientRect().width,
        contentShellWidth: main.parentElement?.getBoundingClientRect().width ?? 0,
        mainPaddingLeft: Number.parseFloat(mainStyle.paddingLeft),
        mainPaddingRight: Number.parseFloat(mainStyle.paddingRight),
        mainWidth: main.getBoundingClientRect().width,
        navigationColor: navigationStyle.color,
        navigationSize: Number.parseFloat(navigationStyle.fontSize),
        navigationWeight: navigationStyle.fontWeight,
        mutedTextColor: window.getComputedStyle(mutedText).color,
      };
    });

    expect(layout.scrollWidth).toBeLessThanOrEqual(layout.clientWidth);
    expect(layout.titleSize).toBeGreaterThanOrEqual(22.5);
    expect(layout.titleSize).toBeLessThanOrEqual(28);
    expect(layout.titleWeight).toBe('450');
    expect(layout.titleColor).toBe('rgb(0, 0, 0)');
    expect(layout.descriptionColor).toBe('rgb(0, 0, 0)');
    expect(layout.navigationSize).toBe(viewport.width >= 1280 ? 13 : 14);
    expect(layout.navigationWeight).toBe('350');
    expect(layout.navigationColor).toBe('rgb(0, 0, 0)');
    expect(layout.mutedTextColor).toBe('rgb(0, 0, 0)');
    expect(layout.mainWidth).toBeCloseTo(layout.contentShellWidth, 0);
    expect(layout.mainPaddingLeft).toBe(layout.mainPaddingRight);
    expect(layout.mainPaddingLeft).toBeGreaterThanOrEqual(16);
    expect(layout.mainPaddingLeft).toBeLessThanOrEqual(48);
    expect(layout.headerWidth).toBeCloseTo(layout.contentWidth, 0);
    expect(layout.contentWidthPolicy).toBe('wide');
    expect(layout.contentWidth).toBeLessThanOrEqual(1920);
    if (viewport.width === 3840) expect(layout.contentWidth).toBeCloseTo(1920, 0);
  }

  await page.setViewportSize({ width: 3840, height: 2160 });
  await page.goto('/timetable');
  await expect(page.getByRole('heading', { name: 'Master timetable' })).toBeVisible();
  const wideLayout = await page.evaluate(() => ({
    contentWidth:
      document.querySelector<HTMLElement>('[data-layout-content]')?.getBoundingClientRect().width ??
      0,
    headerWidth:
      document.querySelector<HTMLElement>('[data-layout-header]')?.getBoundingClientRect().width ??
      0,
  }));
  expect(wideLayout.contentWidth).toBeCloseTo(1920, 0);
  expect(wideLayout.headerWidth).toBeCloseTo(wideLayout.contentWidth, 0);

  await page.evaluate(() => {
    const select = document.createElement('select');
    const option = document.createElement('option');
    select.className = 'form-input';
    select.dataset.testid = 'caret-position-select';
    select.setAttribute('aria-label', 'Caret position fixture');
    option.textContent = 'No department';
    select.append(option);
    document.querySelector('#main-content')?.append(select);
  });

  const select = page.getByTestId('caret-position-select');
  await expect(select).toBeVisible();

  const lightSelect = await select.evaluate((element) => {
    const style = window.getComputedStyle(element);

    return {
      appearance: style.appearance,
      backgroundImage: style.backgroundImage,
      backgroundPositionX: style.backgroundPositionX,
      backgroundRepeat: style.backgroundRepeat,
      backgroundSize: Number.parseFloat(style.backgroundSize),
      paddingRight: Number.parseFloat(style.paddingRight),
    };
  });

  expect(lightSelect.appearance).toBe('none');
  expect(lightSelect.backgroundImage).not.toBe('none');
  expect(lightSelect.backgroundPositionX).toContain('100%');
  expect(lightSelect.backgroundRepeat).toBe('no-repeat');
  expect(lightSelect.backgroundSize).toBeGreaterThanOrEqual(15);
  expect(lightSelect.backgroundSize).toBeLessThanOrEqual(16);
  expect(lightSelect.paddingRight).toBeGreaterThanOrEqual(41.25);
  expect(lightSelect.paddingRight).toBeLessThanOrEqual(44);

  await page.getByRole('button', { name: 'Use dark theme' }).click();
  await expect(page.locator('html')).toHaveClass(/dark/);
  await expect
    .poll(() => select.evaluate((element) => window.getComputedStyle(element).backgroundImage))
    .not.toBe(lightSelect.backgroundImage);

  const darkTheme = await page.evaluate(() => {
    const mutedText = document.querySelector<HTMLElement>('.text-slate-500');
    const sidebar = document.querySelector<HTMLElement>('aside');
    const header = document.querySelector<HTMLElement>('header');
    const panel = document.querySelector<HTMLElement>('#main-content [class*="dark:bg-slate-900"]');
    if (!mutedText || !sidebar || !header || !panel) {
      throw new Error('Expected dark theme application elements.');
    }

    return {
      canvasColor: window.getComputedStyle(document.body).backgroundColor,
      headerBorderColor: window.getComputedStyle(header).borderBottomColor,
      headerColor: window.getComputedStyle(header).backgroundColor,
      mutedTextColor: window.getComputedStyle(mutedText).color,
      panelColor: window.getComputedStyle(panel).backgroundColor,
      sidebarBorderColor: window.getComputedStyle(sidebar).borderRightColor,
      sidebarColor: window.getComputedStyle(sidebar).backgroundColor,
    };
  });

  expect(darkTheme.canvasColor).toBe('rgb(13, 13, 13)');
  expect(darkTheme.headerBorderColor).toBe('rgba(255, 255, 255, 0.05)');
  expect(darkTheme.headerColor).toBe('rgba(18, 18, 18, 0.95)');
  expect(darkTheme.mutedTextColor).toBe('rgb(184, 184, 184)');
  expect(darkTheme.panelColor).toBe('rgb(23, 23, 23)');
  expect(darkTheme.sidebarBorderColor).toBe('rgba(255, 255, 255, 0.05)');
  expect(darkTheme.sidebarColor).toBe('rgb(18, 18, 18)');
});

test('applies the saved dark theme to pages outside the dashboard shell', async ({ page }) => {
  await page.addInitScript(() => localStorage.setItem('classpilot-theme', 'dark'));
  await page.goto('/forgot-password');
  await expect(page.getByRole('heading', { name: 'Forgot your password?' })).toBeVisible();
  await expect(page.locator('html')).toHaveCSS('color-scheme', 'dark');
  await expect(page.getByRole('textbox', { name: 'Email address' })).toHaveCSS(
    'background-color',
    'rgb(10, 10, 10)',
  );
});
