// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import vectors from '../../../../tests/shared/order-keys.json';
import { compareKeys, keyBetween } from './orderKeys';

// The vectors the server's tests use too (ADR 0008), so both sides order alike.
interface Between {
  a: string | null;
  b: string | null;
  key?: string;
  error?: boolean;
}

describe('keyBetween', () => {
  it.each((vectors.between as Between[]).map((vector) => [vector.a, vector.b, vector]))(
    'between %s and %s gives the reference key',
    (a, b, vector) => {
      if (vector.error === true) {
        expect(() => keyBetween(a, b)).toThrow();
      } else {
        expect(keyBetween(a, b)).toBe(vector.key);
      }
    },
  );

  it('keeps finding keys in the same gap', () => {
    let upper = 'a1';
    for (let index = 0; index < 100; index++) {
      const key = keyBetween('a0', upper);
      expect(compareKeys('a0', key)).toBe(-1);
      expect(compareKeys(key, upper)).toBe(-1);
      upper = key;
    }
  });
});

describe('compareKeys', () => {
  it('compares code unit by code unit, as the database does', () => {
    expect(['a0', 'Zz', 'a0V', 'b'].sort(compareKeys)).toEqual(['Zz', 'a0', 'a0V', 'b']);
  });
});
