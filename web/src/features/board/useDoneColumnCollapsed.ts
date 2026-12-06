// SPDX-License-Identifier: AGPL-3.0-or-later

import { useCallback, useSyncExternalStore } from 'react';

/** One setting for every board of this browser; it isn't stored on the server (requirements §8.1). */
const storageKey = 'flowe.board.doneColumnCollapsed';

const listeners = new Set<() => void>();

function subscribe(listener: () => void) {
  listeners.add(listener);
  // Other tabs of the same browser follow along.
  globalThis.addEventListener('storage', listener);
  return () => {
    listeners.delete(listener);
    globalThis.removeEventListener('storage', listener);
  };
}

function read(): boolean {
  try {
    return globalThis.localStorage.getItem(storageKey) === 'true';
  } catch {
    // Storage can be unavailable, for example in some private windows; the column then starts expanded.
    return false;
  }
}

/** Whether the done column is collapsed into a strip at the board's right edge, and a way to change it. */
export function useDoneColumnCollapsed(): [
  collapsed: boolean,
  setCollapsed: (collapsed: boolean) => void,
] {
  const collapsed = useSyncExternalStore(subscribe, read, () => false);
  const setCollapsed = useCallback((value: boolean) => {
    try {
      globalThis.localStorage.setItem(storageKey, String(value));
    } catch {
      // Without storage the setting can't be kept, and the column stays as it is.
    }
    for (const listener of listeners) {
      listener();
    }
  }, []);
  return [collapsed, setCollapsed];
}
