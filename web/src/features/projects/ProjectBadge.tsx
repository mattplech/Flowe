// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { accentClass, ProjectIcon, type AccentName } from '../../shared/ui';
import styles from './ProjectBadge.module.css';

/** The project's icon in its color, at the start of the dialogs about a project. */
export function ProjectBadge({ color }: { color: AccentName }) {
  return (
    <span className={clsx(styles.badge, accentClass(color))}>
      <ProjectIcon size={16} aria-hidden />
    </span>
  );
}
