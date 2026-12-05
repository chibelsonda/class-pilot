export const SUBJECT_COLOR_PALETTE = [
  '#047857',
  '#1D4ED8',
  '#B91C1C',
  '#7E22CE',
  '#C2410C',
  '#0E7490',
  '#4338CA',
  '#BE185D',
  '#3F6212',
  '#0369A1',
  '#A21CAF',
  '#A16207',
] as const;

export const DEFAULT_SUBJECT_COLOR = SUBJECT_COLOR_PALETTE[0];

export function normalizeSubjectColor(color: string): string {
  return color.trim().toUpperCase();
}

function channelToHex(channel: number): string {
  return Math.round(channel * 255)
    .toString(16)
    .padStart(2, '0')
    .toUpperCase();
}

function hslToHex(hue: number, saturation: number, lightness: number): string {
  const normalizedSaturation = saturation / 100;
  const normalizedLightness = lightness / 100;
  const chroma = (1 - Math.abs(2 * normalizedLightness - 1)) * normalizedSaturation;
  const hueSegment = hue / 60;
  const intermediate = chroma * (1 - Math.abs((hueSegment % 2) - 1));
  const offset = normalizedLightness - chroma / 2;

  let red = 0;
  let green = 0;
  let blue = 0;

  if (hueSegment < 1) [red, green] = [chroma, intermediate];
  else if (hueSegment < 2) [red, green] = [intermediate, chroma];
  else if (hueSegment < 3) [green, blue] = [chroma, intermediate];
  else if (hueSegment < 4) [green, blue] = [intermediate, chroma];
  else if (hueSegment < 5) [red, blue] = [intermediate, chroma];
  else [red, blue] = [chroma, intermediate];

  return `#${channelToHex(red + offset)}${channelToHex(green + offset)}${channelToHex(blue + offset)}`;
}

export function selectUnusedSubjectColor(usedColors: Iterable<string>): string {
  const used = new Set(Array.from(usedColors, normalizeSubjectColor));

  for (const color of SUBJECT_COLOR_PALETTE) {
    if (!used.has(normalizeSubjectColor(color))) return color;
  }

  // Keep producing distinguishable dark colors if a school outgrows the curated palette.
  for (let hue = 0; hue < 360; hue += 7) {
    const color = hslToHex(hue, 68, 38);
    if (!used.has(color)) return color;
  }

  throw new Error('No unused subject display color is available.');
}
