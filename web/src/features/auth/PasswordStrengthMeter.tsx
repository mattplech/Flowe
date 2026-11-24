// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { Label, Meter } from 'react-aria-components';
import type { PasswordStrength } from './passwordStrength';
import styles from './PasswordStrengthMeter.module.css';

const labels = ['Very weak', 'Weak', 'Fair', 'Good', 'Strong'] as const;

/**
 * How easy the password is to guess (requirements §6.1), with zxcvbn's hints while it is too
 * weak. Shown under the password field while the user types.
 */
export function PasswordStrengthMeter({ strength }: { strength: PasswordStrength | undefined }) {
  if (strength === undefined) {
    return null;
  }

  return (
    <div className={styles.strength}>
      <Meter
        className={clsx(styles.meter)}
        value={strength.score}
        minValue={0}
        maxValue={4}
        valueLabel={labels[strength.score]}
      >
        {({ percentage, valueText }) => (
          <>
            <div className={styles.header}>
              <Label>Password strength</Label>
              <span className={clsx(styles.value, strength.tooWeak && styles.weak)}>
                {valueText}
              </span>
            </div>
            <div className={styles.track}>
              <div
                className={clsx(styles.fill, strength.tooWeak && styles.weak)}
                style={{ width: `${String(Math.max(percentage, 5))}%` }}
              />
            </div>
          </>
        )}
      </Meter>
      {strength.tooWeak && (
        <ul className={styles.hints}>
          <li>Flowe needs at least “{labels[strength.minScore]}”.</li>
          {strength.warning !== undefined && <li>{strength.warning}</li>}
          {strength.suggestions.map((suggestion) => (
            <li key={suggestion}>{suggestion}</li>
          ))}
        </ul>
      )}
    </div>
  );
}
