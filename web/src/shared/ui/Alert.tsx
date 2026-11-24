// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ReactNode } from 'react';
import styles from './Alert.module.css';

/** A message about the whole form, announced to screen readers when it appears. */
export function Alert({ children }: { children: ReactNode }) {
  return (
    <div role="alert" className={styles.alert}>
      {children}
    </div>
  );
}
