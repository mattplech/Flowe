// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import {
  Button as AriaButton,
  ToggleButton,
  type ButtonProps as AriaButtonProps,
  type ToggleButtonProps,
} from 'react-aria-components';
import type { Ref } from 'react';
import styles from './IconButton.module.css';

interface Shape {
  /** Every icon button needs a name, since it shows no text. */
  'aria-label': string;
  /** Small (28 px) inside cards, medium (36 px) in the header; medium is outlined. */
  size?: 'small' | 'medium';
  className?: string | undefined;
}

export type IconButtonProps = Omit<AriaButtonProps, 'className'> &
  Shape & {
    /** The button element, for whoever needs to focus it or tell it apart. */
    ref?: Ref<HTMLButtonElement> | undefined;
  };

/**
 * A button that shows only an icon. On touch screens its target grows to 44 px without changing
 * how it looks (requirements §13.5).
 */
export function IconButton({ size = 'small', className, ...props }: IconButtonProps) {
  return <AriaButton {...props} className={clsx(styles.button, styles[size], className)} />;
}

export type IconToggleButtonProps = Omit<ToggleButtonProps, 'className'> & Shape;

/** An icon button that is on or off, such as the favorite star. */
export function IconToggleButton({ size = 'small', className, ...props }: IconToggleButtonProps) {
  return <ToggleButton {...props} className={clsx(styles.button, styles[size], className)} />;
}
