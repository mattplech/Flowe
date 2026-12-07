// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSyncExternalStore } from 'react';

/** Phones, as the layout's CSS treats them. */
export const phoneQuery = '(max-width: 48rem)';

/**
 * Whether a media query matches now, updated when it changes. Where there are no media queries,
 * as in tests, none matches.
 */
export function useMediaQuery(query: string): boolean {
  return useSyncExternalStore(
    (onChange) => {
      if (!hasMediaQueries()) {
        return () => undefined;
      }
      const list = globalThis.matchMedia(query);
      list.addEventListener('change', onChange);
      return () => {
        list.removeEventListener('change', onChange);
      };
    },
    () => hasMediaQueries() && globalThis.matchMedia(query).matches,
    () => false,
  );
}

function hasMediaQueries(): boolean {
  return typeof globalThis.matchMedia === 'function';
}
