// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { accentClass, type AccentName } from './accent';
import styles from './Tag.module.css';
import { VisuallyHidden } from './VisuallyHidden';

export interface TagData {
  id: string;
  name: string;
  color: AccentName;
  /** In the trash: the chip is struck through, as on deleted tasks in the trash view (requirements §8.8). */
  isDeleted?: boolean | undefined;
}

/** A tag chip: tinted fill, text in the same hue (requirements §8.6). */
export function Tag({
  name,
  color,
  isDeleted = false,
  className,
}: Omit<TagData, 'id'> & { className?: string | undefined }) {
  return (
    <span className={clsx(styles.tag, accentClass(color), isDeleted && styles.deleted, className)}>
      {name}
      {isDeleted && <VisuallyHidden> (in the trash)</VisuallyHidden>}
    </span>
  );
}
