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
import { LockIcon } from './icons';
import styles from './TextField.module.css';

export interface TextFieldProps extends Omit<AriaTextFieldProps, 'className'> {
  label: string;
  description?: string;
  /** The small, muted label of the design's dialogs, instead of the pages' larger one. */
  compact?: boolean;
  /** Shown but not editable here, with a lock at its end, such as the username in the settings. */
  locked?: boolean;
}

/**
 * A labelled text field. Inside a {@link Form}, the server's errors for its `name` appear under
 * it, tied to the input so screen readers announce them, and clear once the value changes.
 */
export function TextField({
  label,
  description,
  compact = false,
  locked = false,
  ...props
}: TextFieldProps) {
  return (
    <AriaTextField
      {...props}
      isReadOnly={locked || props.isReadOnly === true}
      className={clsx(styles.field)}
    >
      <Label className={clsx(styles.label, compact && styles.compact)}>{label}</Label>
      {locked ? (
        <div className={styles.withButton}>
          <Input className={clsx(styles.input, styles.inputWithButton, styles.locked)} />
          <LockIcon size={16} className={styles.lock} aria-hidden />
        </div>
      ) : (
        <Input className={clsx(styles.input)} />
      )}
      {description !== undefined && (
        <Text slot="description" className={styles.description}>
          {description}
        </Text>
      )}
      <FieldError className={clsx(styles.error)} />
    </AriaTextField>
  );
}
