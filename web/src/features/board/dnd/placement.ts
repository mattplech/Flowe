// SPDX-License-Identifier: AGPL-3.0-or-later

// Drop positions computed from data (ADR 0023, ADR 0039): from the column's task IDs and the measured slot
// heights, never from the DOM rectangles of the cards that happen to be mounted. Virtualized and
// plain columns therefore resolve every position, on screen or off it, the same way.
//
// A "slot" is a card plus the gap below it. The dragged card's own slot collapses while it is
// dragged, and a placeholder slot of the dragged card's height opens at the target index. Target
// indexes count the column's cards without the dragged one, so they are the final index.

export interface Slot {
  start: number;
  size: number;
}

/** The slots of the cards left in a column (the dragged card excluded), with a placeholder of
 * `placeholderSize` opened before rest index `placeholderIndex` (or none when it is -1). */
export function layoutSlots(
  sizes: readonly number[],
  placeholderIndex: number,
  placeholderSize: number,
): { slots: Slot[]; placeholder: Slot | null; total: number } {
  const slots: Slot[] = [];
  let offset = 0;
  let placeholder: Slot | null = null;
  sizes.forEach((size, index) => {
    if (index === placeholderIndex) {
      placeholder = { start: offset, size: placeholderSize };
      offset += placeholderSize;
    }
    slots.push({ start: offset, size });
    offset += size;
  });
  if (placeholderIndex >= sizes.length) {
    placeholder = { start: offset, size: placeholderSize };
    offset += placeholderSize;
  }
  return { slots, placeholder, total: offset };
}

/**
 * The target index for a probe at `y` (content coordinates of the column, scroll included).
 * The probe passes a card once it is below the card's middle, as displayed with the current
 * placeholder, so the target doesn't flip back and forth while the placeholder moves.
 */
export function targetIndex(
  sizes: readonly number[],
  y: number,
  placeholderIndex: number,
  placeholderSize: number,
): number {
  const { slots } = layoutSlots(sizes, placeholderIndex, placeholderSize);
  let index = 0;
  for (const slot of slots) {
    if (y > slot.start + slot.size / 2) index++;
    else break;
  }
  return index;
}

export interface Target {
  columnId: string;
  index: number;
}

export type Direction = 'up' | 'down' | 'left' | 'right';

/** The next target of a keyboard move. `restLengths` holds each column's card count without the
 * dragged card. Moving sideways keeps the index where the next column has room for it. */
export function nextTarget(
  target: Target,
  direction: Direction,
  columnOrder: readonly string[],
  restLengths: ReadonlyMap<string, number>,
): Target {
  const length = restLengths.get(target.columnId) ?? 0;
  switch (direction) {
    case 'up':
      return { ...target, index: Math.max(0, target.index - 1) };
    case 'down':
      return { ...target, index: Math.min(length, target.index + 1) };
    case 'left':
    case 'right': {
      const position = columnOrder.indexOf(target.columnId) + (direction === 'left' ? -1 : 1);
      const columnId = columnOrder[position];
      if (columnId === undefined) return target;
      return { columnId, index: Math.min(target.index, restLengths.get(columnId) ?? 0) };
    }
  }
}

/**
 * The neighbours of a drop at `index` among the target column's other tasks, as a move names them
 * (requirements §8.4): the task it goes after, and the one it goes before.
 */
export function neighboursAt(
  rest: readonly string[],
  index: number,
): { after: string | undefined; before: string | undefined } {
  return { after: index > 0 ? rest[index - 1] : undefined, before: rest[index] };
}

/**
 * The index among the other columns at which a dragged column lands: past every column whose
 * middle the pointer has passed. `middles` are the other columns' middles, left to right.
 */
export function columnIndexAt(middles: readonly number[], x: number): number {
  let index = 0;
  while (index < middles.length && x > (middles[index] ?? 0)) {
    index++;
  }
  return index;
}

/** Scroll position that brings the slot into view with a margin, or the current one if it is. */
export function scrollToReveal(
  slot: Slot,
  scrollTop: number,
  viewportHeight: number,
  margin: number,
): number {
  if (slot.start - margin < scrollTop) return Math.max(0, slot.start - margin);
  if (slot.start + slot.size + margin > scrollTop + viewportHeight)
    return slot.start + slot.size + margin - viewportHeight;
  return scrollTop;
}
