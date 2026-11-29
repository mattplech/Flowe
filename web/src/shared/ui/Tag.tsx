// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { accentClass, type AccentName } from './accent';
import styles from './Tag.module.css';

export interface TagData {
  id: string;
  name: string;
  color: AccentName;
}

/** A tag chip: tinted fill, text in the same hue (requirements §8.6). */
export function Tag({
  name,
  color,
  className,
}: Omit<TagData, 'id'> & { className?: string | undefined }) {
  return <span className={clsx(styles.tag, accentClass(color), className)}>{name}</span>;
}
