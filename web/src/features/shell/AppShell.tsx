// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link } from '@tanstack/react-router';
import type { ReactNode } from 'react';
import { SiteFooter } from '../auth';
import { IconButton, Logo, MenuIcon } from '../../shared/ui';
import styles from './AppShell.module.css';
import { CommandPaletteTrigger } from './CommandPaletteTrigger';
import { UserMenu } from './UserMenu';

/**
 * The frame of every page of the signed-in app (requirements §13.2): the navigation menu button
 * and the logo on the left of the header, the command palette's search field and the user menu
 * on the right, and the footer below the page.
 *
 * The navigation menu arrives with the Teams step and the command palette later (§13.7); until
 * then their controls are shown, but disabled.
 */
export function AppShell({ children }: { children: ReactNode }) {
  return (
    <div className={styles.shell}>
      <a href="#main" className={styles.skipLink}>
        Skip to content
      </a>
      <header className={styles.header}>
        <div className={styles.headerContent}>
          <div className={styles.start}>
            <IconButton aria-label="Navigation menu" className={styles.menuButton} isDisabled>
              <MenuIcon size={20} />
            </IconButton>
            <span className={styles.divider} />
            <Link to="/" className={styles.home}>
              <Logo />
            </Link>
          </div>
          <div className={styles.end}>
            <CommandPaletteTrigger />
            <UserMenu />
          </div>
        </div>
      </header>
      <main id="main" className={styles.main} tabIndex={-1}>
        {children}
      </main>
      <SiteFooter />
    </div>
  );
}
