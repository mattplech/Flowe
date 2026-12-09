// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link } from '@tanstack/react-router';
import { useQuery, useSuspenseQuery } from '@tanstack/react-query';
import { useCallback, useId, useRef, useState, type ReactNode } from 'react';
import { ReauthenticationProvider, sessionQuery, SiteFooter } from '../auth';
import { NavigationMenu, ownInvitationsQuery } from '../projects';
import { count, RegionalSettingsProvider } from '../../shared/lib';
import { IconButton, Logo, MenuIcon, phoneQuery, useMediaQuery } from '../../shared/ui';
import styles from './AppShell.module.css';
import { UserMenu } from './UserMenu';
import { useHiddenWhileScrollingDown } from './useHiddenWhileScrollingDown';

/**
 * The frame of every page of the signed-in app (requirements §13.2): the navigation menu button
 * and the logo on the left of the header, the user menu on the right, and the footer below the
 * page.
 *
 * The header stays at the top of the window while the page scrolls. On phones it moves out of view
 * while the page scrolls down, and comes back as soon as it scrolls up, or when something in it
 * gets keyboard focus.
 *
 * The menu button shows how many project invitations are pending (requirements §13.2), and opens
 * and closes the navigation menu, a panel below the header. While it is open
 * the page and the footer beside it are inert, and the header stays in view; the panel is made on
 * first use, so pages that never open it don't load its projects. The command palette's search
 * field joins the user menu with the palette (§13.7), and is hidden until then (§13.2).
 *
 * Pages run sensitive actions through `useReauthentication`, which asks for the password when the
 * last confirmation is older than 15 minutes (requirements §6.4).
 *
 * A page whose root carries `data-fills-viewport`, such as a board, gets exactly the window's
 * height: on desktops with the footer in view, on phones with the footer below the window's edge.
 *
 * The user's regional settings reach every page through `RegionalSettingsProvider` (requirements
 * §13.3). The appearance settings belong to the device and are applied at start-up, before the
 * session loads (`restoreAppearance`).
 */
export function AppShell({ children }: { children: ReactNode }) {
  const isHeaderHidden = useHiddenWhileScrollingDown(useMediaQuery(phoneQuery));
  const [isMenuOpen, setMenuOpen] = useState(false);
  const [isMenuMade, setMenuMade] = useState(false);
  const menuButtonRef = useRef<HTMLButtonElement>(null);
  const menuId = useId();
  const closeMenu = useCallback(() => {
    setMenuOpen(false);
  }, []);
  const pendingInvitations = useQuery(ownInvitationsQuery).data?.length ?? 0;
  const { timeZone, dateFormat, timeFormat, firstDayOfWeek } =
    useSuspenseQuery(sessionQuery).data.user.preferences;

  return (
    <div className={styles.shell}>
      <a href="#main" className={styles.skipLink} inert={isMenuOpen}>
        Skip to content
      </a>
      <div className={styles.frame}>
        <header
          className={styles.header}
          data-hidden={(isHeaderHidden && !isMenuOpen) || undefined}
        >
          <div className={styles.headerContent}>
            <div className={styles.start}>
              <IconButton
                ref={menuButtonRef}
                aria-label={
                  pendingInvitations > 0
                    ? `Navigation menu, ${count(pendingInvitations, 'pending invitation')}`
                    : 'Navigation menu'
                }
                aria-expanded={isMenuOpen}
                {...(isMenuMade ? { 'aria-controls': menuId } : {})}
                className={styles.menuButton}
                onPress={() => {
                  setMenuMade(true);
                  setMenuOpen((open) => !open);
                }}
              >
                <MenuIcon size={20} />
                {pendingInvitations > 0 && (
                  <span className={styles.badge} aria-hidden>
                    {pendingInvitations}
                  </span>
                )}
              </IconButton>
              <span className={styles.divider} />
              <Link to="/" className={styles.home}>
                <Logo />
              </Link>
            </div>
            <div className={styles.end}>
              <UserMenu />
            </div>
          </div>
          {isMenuMade && (
            <NavigationMenu
              id={menuId}
              isOpen={isMenuOpen}
              onClose={closeMenu}
              menuButtonRef={menuButtonRef}
            />
          )}
        </header>
        <main id="main" className={styles.main} tabIndex={-1} inert={isMenuOpen}>
          <RegionalSettingsProvider settings={{ timeZone, dateFormat, timeFormat, firstDayOfWeek }}>
            <ReauthenticationProvider>{children}</ReauthenticationProvider>
          </RegionalSettingsProvider>
        </main>
      </div>
      <div className={styles.footer} inert={isMenuOpen}>
        <SiteFooter />
      </div>
    </div>
  );
}
