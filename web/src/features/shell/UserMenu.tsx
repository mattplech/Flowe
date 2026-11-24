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
import { sessionQuery, useSignOut, useSourceCodeUrl } from '../auth';
import { initialsOf } from './initials';
import styles from './UserMenu.module.css';

/**
 * The user's avatar, opening a menu with their name, Source code and Sign out (requirements
 * §13.2). Settings and the admin area join it with those pages.
 */
export function UserMenu() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const sourceCodeUrl = useSourceCodeUrl();
  const signOut = useSignOut();
  const navigate = useNavigate();

  const onAction = (key: React.Key) => {
    if (key === 'sign-out') {
      signOut.mutate(undefined, { onSuccess: () => void navigate({ to: '/sign-in' }) });
    }
  };

  return (
    <MenuTrigger>
      {/* The hidden text names the button, so the initials need no accessible name of their own. */}
      <Button className={clsx(styles.avatar)}>
        <span aria-hidden="true">{initialsOf(user.displayName)}</span>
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
            <MenuItem
              id="source-code"
              className={clsx(styles.item)}
              href={sourceCodeUrl}
              target="_blank"
              rel="noreferrer"
            >
              Source code
            </MenuItem>
            <MenuItem id="sign-out" className={clsx(styles.item)}>
              Sign out
            </MenuItem>
          </MenuSection>
        </Menu>
      </Popover>
    </MenuTrigger>
  );
}
