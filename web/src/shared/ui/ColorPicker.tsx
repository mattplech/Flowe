// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { Label, RadioButton, RadioField, RadioGroup } from 'react-aria-components';
import { accentClass, accentNames, type AccentName } from './accent';
import styles from './ColorPicker.module.css';

/**
 * A choice of one color of the tag palette (requirements §8.6), such as a project's: a row of
 * swatches, one selected, with an optional preview of what the color is for beside them.
 */
export function ColorPicker({
  label,
  value,
  onChange,
  preview,
}: {
  label: string;
  value: AccentName;
  onChange: (color: AccentName) => void;
  preview?: ReactNode;
}) {
  return (
    <RadioGroup
      value={value}
      onChange={(color) => {
        const accent = accentNames.find((name) => name === color);
        if (accent !== undefined) {
          onChange(accent);
        }
      }}
      orientation="horizontal"
      className={clsx(styles.group)}
    >
      <Label className={clsx(styles.label)}>{label}</Label>
      <div className={clsx(styles.row)}>
        {preview}
        <div className={clsx(styles.swatches)}>
          {accentNames.map((color) => (
            <RadioField
              key={color}
              value={color}
              aria-label={nameOf(color)}
              className={clsx(styles.option)}
            >
              <RadioButton className={clsx(styles.swatch, accentClass(color))} />
            </RadioField>
          ))}
        </div>
      </div>
    </RadioGroup>
  );
}

function nameOf(color: AccentName): string {
  return color.charAt(0).toUpperCase() + color.slice(1);
}
