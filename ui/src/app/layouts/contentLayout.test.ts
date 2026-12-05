import { describe, expect, it } from 'vitest';
import { contentWidthClasses, resolveContentWidth } from './contentLayout';

describe('content layout policy', () => {
  it('uses the standard capped canvas unless a route explicitly requests wide content', () => {
    expect(resolveContentWidth(undefined)).toBe('standard');
    expect(resolveContentWidth('unsupported')).toBe('standard');
    expect(resolveContentWidth('wide')).toBe('wide');
  });

  it('keeps both supported layouts fluid with high-resolution caps', () => {
    expect(contentWidthClasses.standard).toBe('max-w-[1600px]');
    expect(contentWidthClasses.wide).toBe('max-w-[1920px]');
  });
});
