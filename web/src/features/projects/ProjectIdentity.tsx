// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link } from '@tanstack/react-router';
import clsx from 'clsx';
import type { ReactNode } from 'react';
import { accentClass, ProjectIcon, type AccentName } from '../../shared/ui';
import styles from './ProjectIdentity.module.css';

/**
 * The top of a project card: the project's icon in its color, its name and a line about it. Every
 * project shows the same placeholder icon until projects get icons of their own (requirements §7.1).
 */
export function ProjectIdentity({
  name,
  color,
  meta,
  actions,
  projectKey,
}: {
  name: string;
  color: AccentName;
  meta: ReactNode;
  actions?: ReactNode;
  /** The project whose board the name opens; the whole card is the link's target area. */
  projectKey?: string;
}) {
  return (
    <div className={styles.identity}>
      <span className={clsx(styles.icon, accentClass(color))}>
        <ProjectIcon size={22} />
      </span>
      <div className={styles.text}>
        <h3 className={styles.name}>
          {projectKey === undefined ? (
            <bdi>{name}</bdi>
          ) : (
            <Link to="/p/$key" params={{ key: projectKey }} className={styles.link}>
              <bdi>{name}</bdi>
            </Link>
          )}
        </h3>
        <p className={styles.meta}>{meta}</p>
      </div>
      {actions !== undefined && <div className={styles.actions}>{actions}</div>}
    </div>
  );
}
