// SPDX-License-Identifier: AGPL-3.0-or-later

import { useEffect, useState } from 'react';

/** How far the page scrolls in one direction before the header follows it, against jitter. */
const scrollThreshold = 8;

/** Near the top of the page the header is always shown. */
const topZone = 64;

/**
 * Whether the header should get out of the way: true after the page scrolls down, false again
 * once it scrolls up or comes near its top (requirements §13.2). Only while `isEnabled`, on phones;
 * otherwise always false.
 */
export function useHiddenWhileScrollingDown(isEnabled: boolean): boolean {
  const [isHidden, setIsHidden] = useState(false);

  useEffect(() => {
    if (!isEnabled) {
      return undefined;
    }
    let last = scrollPosition();
    const onScroll = () => {
      const position = scrollPosition();
      if (position <= topZone) {
        setIsHidden(false);
        last = position;
        return;
      }
      if (Math.abs(position - last) < scrollThreshold) {
        return;
      }
      setIsHidden(position > last);
      last = position;
    };
    window.addEventListener('scroll', onScroll, { passive: true });
    return () => {
      window.removeEventListener('scroll', onScroll);
      setIsHidden(false);
    };
  }, [isEnabled]);

  return isEnabled && isHidden;
}

/**
 * The page's scroll position, kept within the page, so that the bounce past either end on
 * touch screens doesn't count as scrolling back.
 */
function scrollPosition(): number {
  const end = document.documentElement.scrollHeight - window.innerHeight;
  return Math.min(Math.max(window.scrollY, 0), Math.max(end, 0));
}
