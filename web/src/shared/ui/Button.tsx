// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { Button as AriaButton, type ButtonProps as AriaButtonProps } from 'react-aria-components';
import styles from './Button.module.css';

export interface ButtonProps extends Omit<AriaButtonProps, 'className'> {
  /**
   * Primary for the main action, secondary (outlined) for its alternative, quiet for the rest,
   * and danger for an action that destroys something, such as confirming a deletion.
   */
  variant?: 'primary' | 'secondary' | 'quiet' | 'danger';
  className?: string | undefined;
}

export function Button({ variant = 'primary', className, ...props }: ButtonProps) {
  return <AriaButton {...props} className={clsx(styles.button, styles[variant], className)} />;
}
