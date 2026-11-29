// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { initialsOf } from './initials';

describe('initialsOf', () => {
  it.each([
    ['Jana Nováková', 'JN'],
    ['jana', 'J'],
    ['Jana Marie Nováková', 'JN'],
    ['  Šárka   Dvořáková ', 'ŠD'],
    ['\u{1F469}‍\u{1F4BB} Jana', '\u{1F469}‍\u{1F4BB}J'],
  ])('%s gives %s', (name, initials) => {
    expect(initialsOf(name)).toBe(initials);
  });
});
