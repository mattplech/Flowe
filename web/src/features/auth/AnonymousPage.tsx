// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ReactNode } from 'react';
import styles from './AnonymousPage.module.css';
import { SourceCodeLink } from './SourceCodeLink';

/**
 * The frame of the pages reachable without signing in: setup and sign-in now, registration and
 * password reset later. Each shows the Source code link in its footer (requirements §13.2).
 */
export function AnonymousPage({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className={styles.page}>
      <main className={styles.card}>
        <p className={styles.brand}>Flowe</p>
        <h1>{title}</h1>
        {children}
      </main>
      <footer className={styles.footer}>
        <SourceCodeLink />
      </footer>
    </div>
  );
}
