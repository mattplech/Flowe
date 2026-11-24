// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { estimatePasswordStrength } from './passwordStrength';

describe('estimatePasswordStrength', () => {
  it('finds a common password with a suffix too weak', async () => {
    const strength = await estimatePasswordStrength('testpassword123', [], 3);

    expect(strength.score).toBe(1);
    expect(strength.tooWeak).toBe(true);
    expect(strength.warning).toBe('This is similar to a commonly used password.');
  });

  it('accepts a few unrelated words', async () => {
    const strength = await estimatePasswordStrength('analytical engine notes', [], 3);

    expect(strength.tooWeak).toBe(false);
    expect(strength.suggestions).toEqual([]);
  });

  it('counts the words of the account against the password', async () => {
    const password = 'nováková2026';

    expect((await estimatePasswordStrength(password, [], 3)).tooWeak).toBe(false);
    expect((await estimatePasswordStrength(password, ['jana', 'Jana Nováková'], 3)).tooWeak).toBe(
      true,
    );
  });

  it('measures against the server’s threshold', async () => {
    // zxcvbn scores it 3: enough by default, not with the threshold at 4.
    expect((await estimatePasswordStrength('floweboard12', [], 3)).tooWeak).toBe(false);
    expect((await estimatePasswordStrength('floweboard12', [], 4)).tooWeak).toBe(true);
  });
});
