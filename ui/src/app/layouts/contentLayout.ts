export const contentWidths = ['standard', 'wide'] as const;

export type ContentWidth = (typeof contentWidths)[number];

export const contentWidthClasses: Record<ContentWidth, string> = {
  standard: 'max-w-[1600px]',
  wide: 'max-w-[1920px]',
};

export function resolveContentWidth(value: unknown): ContentWidth {
  return value === 'wide' ? 'wide' : 'standard';
}
