// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { accents, palettes, priorities, priorityNames, type Palette } from './tokens';

/**
 * WCAG AA contrast in both themes (requirements §13.1, architecture: Design tokens and themes):
 * at least 4.5:1 for every text color on the backgrounds it appears on, and 3:1 for the borders
 * of controls, the focus ring and icons that carry meaning on their own, such as the priority
 * bars on every background a card, the task dialog or its conflict notice puts them on.
 *
 * The trash view's tinted backgrounds are included (requirements §8.6, §8.8): a column in the trash
 * is filled with `dangerSurface` and outlined in `danger`, and carries the column's name, its
 * "Deleted" label and who deleted it; the tags there are chips whose tint is solid, so they keep
 * their own contrast on it.
 */
const textPairs: [foreground: keyof Palette, background: keyof Palette][] = [
  ['text', 'background'],
  ['text', 'surface'],
  ['text', 'surfaceRaised'],
  ['textMuted', 'background'],
  ['textMuted', 'surface'],
  ['textMuted', 'surfaceRaised'],
  ['textMuted', 'surfaceRaisedOnSurface'],
  ['link', 'surface'],
  ['link', 'background'],
  ['link', 'primarySoft'],
  ['primary', 'surface'],
  ['onPrimary', 'primary'],
  ['onPrimary', 'primaryHover'],
  ['onPrimary', 'primaryPressed'],
  ['success', 'surface'],
  ['danger', 'surface'],
  ['text', 'dangerSurface'],
  // The labels and the hint of the conflict notice, and who deleted a column in the trash.
  ['textMuted', 'dangerSurface'],
  // A column in the trash: its "Deleted" label on its fill.
  ['danger', 'dangerSurface'],
];

const interfacePairs: [foreground: keyof Palette, background: keyof Palette][] = [
  ['border', 'surface'],
  ['border', 'background'],
  ['focus', 'surface'],
  ['focus', 'background'],
  ['favorite', 'surface'],
  // The dashed outline of a column in the trash, against the page.
  ['danger', 'background'],
];

describe.each(Object.entries(palettes))('the %s theme', (theme, palette) => {
  it.each(textPairs)('%s on %s has a contrast of at least 4.5:1', (foreground, background) => {
    expect(contrast(palette[foreground], palette[background])).toBeGreaterThanOrEqual(4.5);
  });

  it.each(interfacePairs)('%s on %s has a contrast of at least 3:1', (foreground, background) => {
    expect(contrast(palette[foreground], palette[background])).toBeGreaterThanOrEqual(3);
  });

  const priority = priorities[theme as keyof typeof priorities];
  it.each(
    priorityNames.flatMap((level) =>
      (['background', 'surface', 'primarySoft', 'dangerSurface'] as const).map(
        (background) => [level, background] as const,
      ),
    ),
  )('the %s priority on %s has a contrast of at least 3:1', (level, background) => {
    expect(contrast(priority[level], palette[background])).toBeGreaterThanOrEqual(3);
  });

  it('the mark of the critical badge has a contrast of at least 3:1', () => {
    expect(contrast(palette.surface, priority.critical)).toBeGreaterThanOrEqual(3);
  });

  it.each(Object.entries(accents[theme as keyof typeof accents]))(
    'the %s accent has a contrast of at least 4.5:1',
    (_, accent) => {
      expect(contrast(accent.strong, accent.soft)).toBeGreaterThanOrEqual(4.5);
    },
  );

  // A column's dot in its color stays visible on the fill of a column in the trash.
  it.each(Object.entries(accents[theme as keyof typeof accents]))(
    'the %s accent stands out on a column in the trash at 3:1',
    (_, accent) => {
      expect(contrast(accent.strong, palette.dangerSurface)).toBeGreaterThanOrEqual(3);
    },
  );
});

function contrast(first: string, second: string): number {
  const [lighter, darker] = [luminance(first), luminance(second)].sort((a, b) => b - a) as [
    number,
    number,
  ];
  return (lighter + 0.05) / (darker + 0.05);
}

function luminance(hex: string): number {
  const channels = [1, 3, 5].map((start) => Number.parseInt(hex.slice(start, start + 2), 16) / 255);
  const [red = 0, green = 0, blue = 0] = channels.map((channel) =>
    channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4,
  );
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
}
