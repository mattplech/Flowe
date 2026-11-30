// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { layoutSlots, moveBetween, nextTarget, scrollToReveal, targetIndex } from './placement.ts';

describe('layoutSlots', () => {
  it('opens the placeholder before the given card', () => {
    const { slots, placeholder, total } = layoutSlots([100, 50, 80], 1, 60);
    expect(slots.map((slot) => slot.start)).toEqual([0, 160, 210]);
    expect(placeholder).toEqual({ start: 100, size: 60 });
    expect(total).toBe(290);
  });

  it('opens the placeholder at the end', () => {
    expect(layoutSlots([100, 50], 2, 60).placeholder).toEqual({ start: 150, size: 60 });
  });

  it('has no placeholder outside the target column', () => {
    expect(layoutSlots([100, 50], -1, 60).placeholder).toBeNull();
  });
});

describe('targetIndex', () => {
  const sizes = [100, 100, 100];

  it('passes a card once the probe is below its middle', () => {
    expect(targetIndex(sizes, 49, -1, 0)).toBe(0);
    expect(targetIndex(sizes, 51, -1, 0)).toBe(1);
    expect(targetIndex(sizes, 251, -1, 0)).toBe(3);
  });

  it('measures against the cards as shifted by the placeholder', () => {
    // Placeholder of 100 at index 0: the first card shows at 100–200, its middle at 150.
    expect(targetIndex(sizes, 140, 0, 100)).toBe(0);
    expect(targetIndex(sizes, 160, 0, 100)).toBe(1);
  });

  it('is stable: the index it returns maps back to itself', () => {
    for (let y = 0; y < 400; y += 7) {
      const first = targetIndex(sizes, y, -1, 0);
      expect(targetIndex(sizes, y, first, 100)).toBe(first);
    }
  });

  it('returns 0 in an empty column', () => {
    expect(targetIndex([], 500, -1, 0)).toBe(0);
  });
});

describe('nextTarget', () => {
  const order = ['a', 'b', 'c'];
  const lengths = new Map([
    ['a', 5],
    ['b', 2],
    ['c', 0],
  ]);

  it('moves up and down within the column, stopping at its ends', () => {
    expect(nextTarget({ columnId: 'a', index: 0 }, 'up', order, lengths).index).toBe(0);
    expect(nextTarget({ columnId: 'a', index: 4 }, 'down', order, lengths).index).toBe(5);
    expect(nextTarget({ columnId: 'a', index: 5 }, 'down', order, lengths).index).toBe(5);
  });

  it('keeps the index across columns where it fits', () => {
    expect(nextTarget({ columnId: 'a', index: 4 }, 'right', order, lengths)).toEqual({
      columnId: 'b',
      index: 2,
    });
    expect(nextTarget({ columnId: 'b', index: 1 }, 'right', order, lengths)).toEqual({
      columnId: 'c',
      index: 0,
    });
  });

  it('stays put at the first and last column', () => {
    const first = { columnId: 'a', index: 1 };
    expect(nextTarget(first, 'left', order, lengths)).toBe(first);
  });
});

describe('moveBetween', () => {
  it('moves within a column', () => {
    expect(moveBetween(['x', 'y', 'z'], null, 'x', 2).from).toEqual(['y', 'z', 'x']);
  });

  it('moves to another column', () => {
    expect(moveBetween(['x', 'y'], ['p'], 'x', 0)).toEqual({ from: ['y'], to: ['x', 'p'] });
  });
});

describe('scrollToReveal', () => {
  it('scrolls only when the slot is out of view', () => {
    expect(scrollToReveal({ start: 100, size: 50 }, 0, 400, 10)).toBe(0);
    expect(scrollToReveal({ start: 1000, size: 50 }, 0, 400, 10)).toBe(660);
    expect(scrollToReveal({ start: 100, size: 50 }, 500, 400, 10)).toBe(90);
  });
});
