// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { accentClass, accentFor } from './accent';
import styles from './Avatar.module.css';
import { initialsOf } from './initials';

export interface AvatarUser {
  id: string;
  displayName: string;
  /** The uploaded avatar's files, 256 and 64 pixels square; without one, the initials stand in. */
  avatar?: { fileId: string; thumbnailFileId: string } | null;
}

/** Where a file is downloaded; an avatar's address never names other content, so browsers cache it. */
export function fileUrl(fileId: string): string {
  return `/api/v1/files/${fileId}`;
}

/**
 * A user's avatar in a circle (requirements §6.1), or their initials, colored by their ID. Small
 * avatars use the 64-pixel file, larger ones the 256-pixel one. Either is decoration: whatever shows
 * the avatar names the user.
 */
export function Avatar({
  user,
  size = 'small',
  className,
}: {
  user: AvatarUser;
  /** Small (24 px) in lists of people, large (36 px) in the header, profile (96 px, 72 on phones) in the settings. */
  size?: 'small' | 'large' | 'profile';
  className?: string | undefined;
}) {
  const image = user.avatar;
  return (
    <span
      className={clsx(styles.avatar, styles[size], accentClass(accentFor(user.id)), className)}
      aria-hidden="true"
    >
      {image ? (
        <img
          className={styles.image}
          src={fileUrl(size === 'small' ? image.thumbnailFileId : image.fileId)}
          alt=""
          draggable={false}
        />
      ) : (
        initialsOf(user.displayName)
      )}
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
