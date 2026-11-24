// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { systemStatusQuery } from './api';
import { estimatePasswordStrength, type PasswordStrength } from './passwordStrength';

/**
 * The strength of the password being typed, or `undefined` while there is none or its estimate
 * is still loading. Words tied to the account (username, display name) count against it, and the
 * threshold is the server's, from the system status.
 */
export function usePasswordStrength(
  password: string,
  userInputs: readonly string[],
): PasswordStrength | undefined {
  const minScore = useSuspenseQuery(systemStatusQuery).data.passwordMinStrength;
  const [estimate, setEstimate] = useState<{ password: string; strength: PasswordStrength }>();
  // A string, so the effect reruns when the words change rather than whenever the array does.
  const inputs = userInputs.join('\n');

  useEffect(() => {
    if (password === '') {
      return;
    }
    let current = true;
    void estimatePasswordStrength(password, inputs.split('\n'), minScore).then((strength) => {
      if (current) {
        setEstimate({ password, strength });
      }
    });
    return () => {
      current = false;
    };
  }, [password, inputs, minScore]);

  return password !== '' && estimate?.password === password ? estimate.strength : undefined;
}
