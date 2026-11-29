// SPDX-License-Identifier: AGPL-3.0-or-later

const graphemes = new Intl.Segmenter(undefined, { granularity: 'grapheme' });

/**
 * The avatar's fallback (requirements §6.1): the first characters of the first and last word,
 * whole characters even when they are made of several code points, such as emoji.
 */
export function initialsOf(displayName: string): string {
  const words = displayName
    .trim()
    .split(/\s+/u)
    .filter((word) => word.length > 0);
  const first = words.at(0);
  const last = words.length > 1 ? words.at(-1) : undefined;
  return [first, last]
    .filter((word): word is string => word !== undefined)
    .map((word) => firstCharacter(word).toLocaleUpperCase())
    .join('');
}

function firstCharacter(word: string): string {
  return graphemes.segment(word)[Symbol.iterator]().next().value?.segment ?? '';
}
