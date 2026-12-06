// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link } from '@tanstack/react-router';
import type { ReactNode } from 'react';
import { SiteFooter } from '../auth';
import { IconButton, Logo, MenuIcon, phoneQuery, useMediaQuery } from '../../shared/ui';
import styles from './AppShell.module.css';
import { CommandPaletteTrigger } from './CommandPaletteTrigger';
import { UserMenu } from './UserMenu';
import { useHiddenWhileScrollingDown } from './useHiddenWhileScrollingDown';

/**
 * The frame of every page of the signed-in app (requirements §13.2): the navigation menu button
 * and the logo on the left of the header, the command palette's search field and the user menu
 * on the right, and the footer below the page.
 *
 * The header stays at the top of the window while the page scrolls. On phones it moves out of view
 * while the page scrolls down, and comes back as soon as it scrolls up, or when something in it
 * gets keyboard focus.
 *
 * The navigation menu arrives with the Teams step and the command palette later (§13.7); until
 * then their controls are shown, but disabled.
 *
 * A page whose root carries `data-fills-viewport`, such as a board, gets exactly the window's
 * height: on desktops with the footer in view, on phones with the footer below the window's edge.
 */
export function AppShell({ children }: { children: ReactNode }) {
  const isHeaderHidden = useHiddenWhileScrollingDown(useMediaQuery(phoneQuery));
  return (
    <div className={styles.shell}>
      <a href="#main" className={styles.skipLink}>
        Skip to content
      </a>
      <div className={styles.frame}>
        <header className={styles.header} data-hidden={isHeaderHidden || undefined}>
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
      </div>
      <SiteFooter />
    </div>
  );
}
