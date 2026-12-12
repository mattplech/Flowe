// SPDX-License-Identifier: AGPL-3.0-or-later

import { accentNames, type AccentName } from '../tokens/tokens';
import styles from './accents.module.css';

export { accentNames, type AccentName };

/** The class that gives an element the soft and strong colors of an accent. */
export function accentClass(accent: AccentName): string | undefined {
  return styles[accent];
}

/** An accent's name for people, such as "Blue". */
export function accentLabel(accent: AccentName): string {
  return accent.charAt(0).toUpperCase() + accent.slice(1);
}

/**
 * A stable accent for something that has no color of its own, such as a user's initials
 * avatar: the same ID always gets the same color.
 */
export function accentFor(id: string): AccentName {
  let hash = 0;
  for (const character of id) {
    hash = (hash * 31 + (character.codePointAt(0) ?? 0)) >>> 0;
  }
  return accentNames[hash % accentNames.length] ?? 'blue';
}
