// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ReactNode } from 'react';
import { Logo } from '../../shared/ui';
import styles from './AnonymousPage.module.css';
import { SiteFooter } from './SiteFooter';

/**
 * The frame of the pages reachable without signing in: setup and sign-in now, registration and
 * password reset later. The logo sits above a card with the form; the footer shows the version
 * and the Source code link (requirements §13.2).
 */
export function AnonymousPage({
  title,
  intro,
  children,
}: {
  title: string;
  /** A sentence under the title. */
  intro?: ReactNode;
  children: ReactNode;
}) {
  return (
    <div className={styles.page}>
      <main className={styles.main}>
        <div className={styles.brand}>
          <Logo />
        </div>
        <div className={styles.card}>
          <div className={styles.heading}>
            <h1 className={styles.title}>{title}</h1>
            {intro !== undefined && <p className={styles.intro}>{intro}</p>}
          </div>
          {children}
        </div>
      </main>
      <SiteFooter />
    </div>
  );
}
