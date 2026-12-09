// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useState } from 'react';
import {
  FieldError,
  Input,
  Label,
  Text,
  TextField as AriaTextField,
  type TextFieldProps as AriaTextFieldProps,
} from 'react-aria-components';
import { IconToggleButton } from './IconButton';
import { HideIcon, ShowIcon } from './icons';
import styles from './TextField.module.css';

export interface PasswordFieldProps extends Omit<AriaTextFieldProps, 'className' | 'type'> {
  label: string;
  description?: string;
  /** The small, muted label of the design's dialogs, instead of the pages' larger one. */
  compact?: boolean;
}

/**
 * A password field with a button that shows the typed password and hides it again (requirements
 * §6.4). The button keeps its name, "Show password"; whether it is on is announced as pressed.
 * Like {@link TextField}, it shows the server's errors for its `name` inside a {@link Form}.
 */
export function PasswordField({
  label,
  description,
  compact = false,
  ...props
}: PasswordFieldProps) {
  const [visible, setVisible] = useState(false);
  return (
    <AriaTextField {...props} type={visible ? 'text' : 'password'} className={clsx(styles.field)}>
      <Label className={clsx(styles.label, compact && styles.compact)}>{label}</Label>
      <div className={clsx(styles.withButton)}>
        <Input className={clsx(styles.input, styles.inputWithButton)} />
        <IconToggleButton
          aria-label="Show password"
          isSelected={visible}
          onChange={setVisible}
          className={clsx(styles.inputButton)}
        >
          {visible ? <HideIcon size={18} /> : <ShowIcon size={18} />}
        </IconToggleButton>
      </div>
      {description !== undefined && (
        <Text slot="description" className={clsx(styles.description)}>
          {description}
        </Text>
      )}
      <FieldError className={clsx(styles.error)} />
    </AriaTextField>
  );
}
