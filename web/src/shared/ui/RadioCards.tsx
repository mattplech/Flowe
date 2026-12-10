// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { Label, RadioButton, RadioField, RadioGroup, Text } from 'react-aria-components';
import styles from './RadioCards.module.css';

export interface RadioCard<K extends string> {
  id: K;
  label: string;
  /** A line under the label, such as what the choice does or an example. */
  description?: string;
}

/**
 * A choice of one among a few options, each a card with its label and an optional description,
 * as the settings page shows them. The arrow keys move between the options.
 */
export function RadioCards<K extends string>({
  label,
  hideLabel = false,
  options,
  value,
  onChange,
}: {
  /** The group's name; with `hideLabel`, for screen readers only, when a heading beside it says the same. */
  label: string;
  hideLabel?: boolean;
  options: readonly RadioCard<K>[];
  value: K;
  onChange: (value: K) => void;
}) {
  return (
    <RadioGroup
      className={clsx(styles.group)}
      value={value}
      onChange={(key) => {
        const option = options.find((candidate) => candidate.id === key);
        if (option !== undefined) {
          onChange(option.id);
        }
      }}
      {...(hideLabel ? { 'aria-label': label } : {})}
    >
      {!hideLabel && <Label className={clsx(styles.label)}>{label}</Label>}
      {options.map((option) => (
        <RadioField key={option.id} value={option.id} className={clsx(styles.card)}>
          <RadioButton className={clsx(styles.button)}>
            <span className={styles.dot} aria-hidden="true" />
            <span className={styles.name}>{option.label}</span>
          </RadioButton>
          {option.description !== undefined && (
            <Text slot="description" className={styles.description}>
              {option.description}
            </Text>
          )}
        </RadioField>
      ))}
    </RadioGroup>
  );
}
