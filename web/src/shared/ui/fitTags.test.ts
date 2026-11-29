// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { visibleTagCount } from './fitTags';

const gap = 6;
const moreWidth = 30;

describe('visibleTagCount', () => {
  it('shows every tag that fits, without a "+N" chip', () => {
    expect(visibleTagCount({ tagWidths: [50, 50, 50], moreWidth, gap, available: 162 })).toBe(3);
  });

  it('leaves room for the "+N" chip when some tags are hidden', () => {
    // Three tags need 162 px; two tags and "+1" need 50 + 6 + 50 + 6 + 30 = 142 px.
    expect(visibleTagCount({ tagWidths: [50, 50, 50], moreWidth, gap, available: 161 })).toBe(2);
    expect(visibleTagCount({ tagWidths: [50, 50, 50], moreWidth, gap, available: 142 })).toBe(2);
  });

  it('drops one more tag when the "+N" chip would not fit beside the last one', () => {
    expect(visibleTagCount({ tagWidths: [50, 50, 50], moreWidth, gap, available: 141 })).toBe(1);
  });

  it('always shows the first tag, which shrinks when even it does not fit', () => {
    expect(visibleTagCount({ tagWidths: [200, 50], moreWidth, gap, available: 120 })).toBe(1);
    expect(visibleTagCount({ tagWidths: [200], moreWidth, gap, available: 120 })).toBe(1);
  });

  it('shows nothing when there are no tags', () => {
    expect(visibleTagCount({ tagWidths: [], moreWidth, gap, available: 100 })).toBe(0);
  });
});
