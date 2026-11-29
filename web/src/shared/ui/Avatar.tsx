// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { accentClass, accentFor } from './accent';
import styles from './Avatar.module.css';
import { initialsOf } from './initials';

export interface AvatarUser {
  id: string;
  displayName: string;
}

/**
 * A user's initials in a circle, colored by their ID (requirements §6.1); uploaded avatars replace
 * them with the profile settings. The initials are decoration: whatever shows the avatar names the
 * user.
 */
export function Avatar({
  user,
  size = 'small',
  className,
}: {
  user: AvatarUser;
  /** Small (24 px) in lists of people, large (36 px) in the header. */
  size?: 'small' | 'large';
  className?: string | undefined;
}) {
  return (
    <span
      className={clsx(styles.avatar, styles[size], accentClass(accentFor(user.id)), className)}
      aria-hidden="true"
    >
      {initialsOf(user.displayName)}
    </span>
  );
}

/**
 * Overlapping avatars of a few people, such as those viewing a project. The list is named for
 * screen readers by the text beside it.
 */
export function AvatarStack({ users, max = 3 }: { users: readonly AvatarUser[]; max?: number }) {
  return (
    <span className={styles.stack}>
      {users.slice(0, max).map((user) => (
        <Avatar key={user.id} user={user} className={styles.stacked} />
      ))}
    </span>
  );
}
