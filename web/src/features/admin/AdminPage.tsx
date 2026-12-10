// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link } from '@tanstack/react-router';
import type { ReactNode } from 'react';
import { LinkIcon } from '../../shared/ui';
import styles from './AdminPage.module.css';

/**
 * The admin area (requirements §6.8): its title, the sections the user's system permissions allow
 * on the left, and the open section. Step 4 of the delivery plan has only the Invites section; Users,
 * Projects, Settings and the Audit log join it with step 8. With a single section, phones show no
 * section list.
 */
export function AdminPage({ children }: { children: ReactNode }) {
  return (
    <div className={styles.page}>
      <h1 className={styles.title}>Admin area</h1>
      <div className={styles.layout}>
        <nav aria-label="Admin area" className={styles.nav}>
          <Link
            to="/admin/invites"
            className={styles.navItem}
            activeProps={{ 'aria-current': 'page' }}
          >
            <LinkIcon size={16} />
            Invites
          </Link>
        </nav>
        <div className={styles.section}>{children}</div>
      </div>
    </div>
  );
}
