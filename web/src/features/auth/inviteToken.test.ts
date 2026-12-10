// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { inviteTokenOf } from './inviteToken';

describe('inviteTokenOf', () => {
  it('reads the token after the hash sign', () => {
    expect(inviteTokenOf('#invite=abc-DEF_123')).toBe('abc-DEF_123');
  });

  it('finds nothing without a token', () => {
    expect(inviteTokenOf('')).toBeUndefined();
    expect(inviteTokenOf('#invite=')).toBeUndefined();
    expect(inviteTokenOf('#something=else')).toBeUndefined();
  });
});
