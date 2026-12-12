// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import styles from './Alert.module.css';

/** A message about the whole form, announced to screen readers when it appears. */
export function Alert({
  children,
  className,
}: {
  children: ReactNode;
  className?: string | undefined;
}) {
  return (
    <div role="alert" className={clsx(styles.alert, className)}>
      {children}
    </div>
  );
}
