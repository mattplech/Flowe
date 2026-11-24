// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import {
  FieldError,
  Input,
  Label,
  Text,
  TextField as AriaTextField,
  type TextFieldProps as AriaTextFieldProps,
} from 'react-aria-components';
import styles from './TextField.module.css';

export interface TextFieldProps extends Omit<AriaTextFieldProps, 'className'> {
  label: string;
  description?: string;
}

/**
 * A labelled text field. Inside a {@link Form}, the server's errors for its `name` appear under
 * it, tied to the input so screen readers announce them, and clear once the value changes.
 */
export function TextField({ label, description, ...props }: TextFieldProps) {
  return (
    <AriaTextField {...props} className={clsx(styles.field)}>
      <Label className={styles.label}>{label}</Label>
      <Input className={clsx(styles.input)} />
      {description !== undefined && (
        <Text slot="description" className={styles.description}>
          {description}
        </Text>
      )}
      <FieldError className={clsx(styles.error)} />
    </AriaTextField>
  );
}
