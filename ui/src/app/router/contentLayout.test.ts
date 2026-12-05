import { describe, expect, it } from 'vitest';
import { routes } from './index';

describe('authenticated route content layouts', () => {
  const appRoutes = routes.find((route) => route.path === '/')?.children ?? [];

  it('declares a supported width for every page rendered inside AppLayout', () => {
    expect(appRoutes.length).toBeGreaterThan(0);

    for (const route of appRoutes) {
      expect(['standard', 'wide'], `${String(route.name)} is missing a content width`).toContain(
        route.meta?.contentWidth,
      );
    }
  });

  it('reserves the wide canvas for dense operational pages', () => {
    const wideRoutes = appRoutes
      .filter((route) => route.meta?.contentWidth === 'wide')
      .map((route) => route.name);

    expect(wideRoutes).toEqual([
      'scheduler',
      'shifts',
      'teacher-availability',
      'teaching-assignments',
      'scheduling-readiness',
      'scheduling-policies',
      'timetable',
      'schedule-views',
      'teacher-portal',
      'substitutions',
      'teachers',
      'members',
      'imports',
    ]);
  });
});
