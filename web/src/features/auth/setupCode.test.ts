// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { formatSetupCode, setupCodeMaxLength } from './setupCode';

describe('formatSetupCode', () => {
  it('capitalizes letters', () => {
    expect(formatSetupCode('ab1')).toBe('AB1');
  });

  it('adds a hyphen once a group is typed', () => {
    expect(formatSetupCode('abcd', 'abc')).toBe('ABCD-');
    expect(formatSetupCode('ABCD-efgh', 'ABCD-efg')).toBe('ABCD-EFGH-');
  });

  it('lets Backspace remove the hyphen', () => {
    expect(formatSetupCode('ABCD', 'ABCD-')).toBe('ABCD');
  });

  it('ignores a hyphen typed after an automatic one', () => {
    expect(formatSetupCode('ABCD--', 'ABCD-')).toBe('ABCD-');
  });

  it.each(['abcd efgh jkmn', 'abcdefghjkmn', ' ABCD-EFGH-JKMN ', 'abcd-efgh-jkmn-pq'])(
    'formats the pasted code %s',
    (pasted) => {
      expect(formatSetupCode(pasted)).toBe('ABCD-EFGH-JKMN');
    },
  );

  it('ends without a hyphen once the code is complete', () => {
    expect(formatSetupCode('ABCD-EFGH-JKMN', 'ABCD-EFGH-JKM')).toHaveLength(setupCodeMaxLength);
  });
});
