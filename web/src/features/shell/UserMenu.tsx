// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useSuspenseQuery } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import {
  Button,
  Header,
  Menu,
  MenuItem,
  MenuSection,
  MenuTrigger,
  Popover,
} from 'react-aria-components';
import { sessionQuery, useSignOut } from '../auth';
import { flushPendingRemovals } from '../../shared/lib';
import { Avatar } from '../../shared/ui';
import styles from './UserMenu.module.css';

/**
 * The user's avatar, opening a menu with their name, Settings, Admin area (only with a system
 * permission) and Sign out (requirements §13.2). The Source code link is in the footer of every page.
 */
export function UserMenu() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const signOut = useSignOut();
  const navigate = useNavigate();

  const onAction = (key: React.Key) => {
    if (key === 'settings') {
      void navigate({ to: '/settings' });
    } else if (key === 'admin') {
      void navigate({ to: '/admin' });
    } else if (key === 'sign-out') {
      // Removals waiting for their "Undo" popup are sent first, while the session still works (ADR 0041).
      void flushPendingRemovals().then(() => {
        signOut.mutate(undefined, { onSuccess: () => void navigate({ to: '/sign-in' }) });
      });
    }
  };

  return (
    <MenuTrigger>
      {/* The hidden text names the button; the avatar is decoration. */}
      <Button className={clsx(styles.trigger)}>
        <Avatar user={user} size="large" />
        <span className={styles.visuallyHidden}>Account of {user.displayName}</span>
      </Button>
      <Popover placement="bottom end" className={clsx(styles.popover)}>
        <Menu className={clsx(styles.menu)} onAction={onAction}>
          <MenuSection>
            <Header className={clsx(styles.who)}>
              {/* Isolated, so a right-to-left name can't reorder the text around it. */}
              <bdi className={styles.name}>{user.displayName}</bdi>
              <span className={styles.username}>@{user.username}</span>
            </Header>
            <MenuItem id="settings" className={clsx(styles.item)}>
              Settings
            </MenuItem>
            {user.systemPermissions.length > 0 && (
              <MenuItem id="admin" className={clsx(styles.item)}>
                Admin area
              </MenuItem>
            )}
            <MenuItem id="sign-out" className={clsx(styles.item)}>
              Sign out
            </MenuItem>
          </MenuSection>
        </Menu>
      </Popover>
    </MenuTrigger>
  );
}
