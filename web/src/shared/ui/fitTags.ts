// SPDX-License-Identifier: AGPL-3.0-or-later

export interface TagMeasurements {
  /** The width of each tag, in order. */
  tagWidths: readonly number[];
  /** The width of the "+N" chip. */
  moreWidth: number;
  gap: number;
  available: number;
}

/**
 * How many tags fit in one line, in order, leaving room for a "+N" chip that counts the rest.
 * The first tag is always shown; when even it doesn't fit, it shrinks and ends in an ellipsis.
 */
export function visibleTagCount({ tagWidths, moreWidth, gap, available }: TagMeasurements): number {
  const count = tagWidths.length;
  let width = 0;
  for (let shown = 1; shown <= count; shown++) {
    width += (tagWidths[shown - 1] ?? 0) + (shown > 1 ? gap : 0);
    const rest = shown < count ? gap + moreWidth : 0;
    if (width + rest > available) {
      return Math.max(1, shown - 1);
    }
  }
  return count;
}
