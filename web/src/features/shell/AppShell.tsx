// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link } from '@tanstack/react-router';
import type { ReactNode } from 'react';
import styles from './AppShell.module.css';
import { UserMenu } from './UserMenu';

/**
 * The frame of every page of the signed-in app (requirements §13.2). The navigation menu on the
 * left of the header arrives with projects; the user menu sits on the right.
 */
export function AppShell({ children }: { children: ReactNode }) {
  return (
    <div className={styles.shell}>
      <a href="#main" className={styles.skipLink}>
        Skip to content
      </a>
      <header className={styles.header}>
        <Link to="/" className={styles.brand}>
          Flowe
        </Link>
        <UserMenu />
      </header>
      <main id="main" className={styles.main} tabIndex={-1}>
        {children}
      </main>
    </div>
  );
}
