// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSyncExternalStore } from 'react';

export type Theme = 'system' | 'light' | 'dark';
export type CardDensity = 'comfortable' | 'compact';
export type ReduceMotion = 'system' | 'on' | 'off';

/**
 * The appearance settings (requirements §13.3), which belong to each device: they are kept in the
 * browser's `localStorage`, never on the server, and the root element carries them for the
 * stylesheets.
 */
export interface Appearance {
  theme: Theme;
  cardDensity: CardDensity;
  reduceMotion: ReduceMotion;
}

export const defaultAppearance: Appearance = {
  theme: 'system',
  cardDensity: 'comfortable',
  reduceMotion: 'system',
};

const storageKey = 'flowe.appearance';
const reducedMotionQuery = '(prefers-reduced-motion: reduce)';

let current: Appearance = defaultAppearance;
const listeners = new Set<() => void>();

/**
 * Applies an appearance on this device and remembers it: `data-theme` overrides the system's light
 * or dark setting, `data-density="compact"` tightens task cards, and `data-reduce-motion` overrides
 * the system's motion setting (`on` or `off`). Values that follow the system leave their attribute
 * out.
 */
export function applyAppearance(appearance: Appearance): void {
  show(appearance);
  try {
    localStorage.setItem(storageKey, JSON.stringify(appearance));
  } catch {
    // Storage may be unavailable, as in a private window; the choice lasts until the page closes.
  }
}

/** At start-up, before the first paint: the appearance this device last chose, or the defaults. */
export function restoreAppearance(): void {
  show(storedAppearance());
}

/** The appearance this device shows, for components, which render again when it changes. */
export function useAppearance(): Appearance {
  return useSyncExternalStore(subscribe, getAppearance, () => defaultAppearance);
}

/**
 * Whether motion should be reduced now (requirements §8.5): the device's setting when it is On or
 * Off, otherwise the system's. For code that animates, such as smooth scrolling and the drag swing.
 */
export function prefersReducedMotion(): boolean {
  if (current.reduceMotion !== 'system') {
    return current.reduceMotion === 'on';
  }
  return (
    typeof globalThis.matchMedia === 'function' && globalThis.matchMedia(reducedMotionQuery).matches
  );
}

/** {@link prefersReducedMotion} for components, which render again when it changes. */
export function usePrefersReducedMotion(): boolean {
  return useSyncExternalStore(subscribeToMotion, prefersReducedMotion, () => false);
}

function getAppearance(): Appearance {
  return current;
}

function show(appearance: Appearance) {
  current = appearance;
  const root = document.documentElement;
  setAttribute(root, 'data-theme', appearance.theme === 'system' ? undefined : appearance.theme);
  setAttribute(root, 'data-density', appearance.cardDensity === 'compact' ? 'compact' : undefined);
  setAttribute(
    root,
    'data-reduce-motion',
    appearance.reduceMotion === 'system' ? undefined : appearance.reduceMotion,
  );
  for (const listener of listeners) {
    listener();
  }
}

function storedAppearance(): Appearance {
  try {
    const stored = localStorage.getItem(storageKey);
    if (stored === null) {
      return defaultAppearance;
    }
    const appearance = JSON.parse(stored) as Partial<Appearance> | null;
    return {
      theme: oneOf(appearance?.theme, ['system', 'light', 'dark'], 'system'),
      cardDensity: oneOf(appearance?.cardDensity, ['comfortable', 'compact'], 'comfortable'),
      reduceMotion: oneOf(appearance?.reduceMotion, ['system', 'on', 'off'], 'system'),
    };
  } catch {
    // Storage may be unavailable, or the entry damaged: the defaults apply.
    return defaultAppearance;
  }
}

function subscribe(listener: () => void): () => void {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}

function subscribeToMotion(listener: () => void): () => void {
  const unsubscribe = subscribe(listener);
  const media =
    typeof globalThis.matchMedia === 'function' ? globalThis.matchMedia(reducedMotionQuery) : null;
  media?.addEventListener('change', listener);
  return () => {
    unsubscribe();
    media?.removeEventListener('change', listener);
  };
}

function setAttribute(element: HTMLElement, name: string, value: string | undefined) {
  if (value === undefined) {
    element.removeAttribute(name);
  } else {
    element.setAttribute(name, value);
  }
}

function oneOf<T extends string>(value: unknown, allowed: readonly T[], fallback: T): T {
  return allowed.includes(value as T) ? (value as T) : fallback;
}
