// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import clsx from 'clsx';
import { systemStatusQuery } from './api';
import styles from './SiteFooter.module.css';

/**
 * The AGPL requires offering the source code of the running version to everyone who uses Flowe
 * over the network (requirements §13.2).
 */
export function useSourceCodeUrl(): string {
  return useSuspenseQuery(systemStatusQuery).data.sourceCodeUrl;
}

/**
 * The footer of every page (requirements §13.2): the running version, and links to what's new in
 * it, to the documentation and to its source code. All three point into the linked source, so an
 * installation that links its own source links its own changelog and documentation too.
 */
export function SiteFooter({ className }: { className?: string }) {
  const status = useSuspenseQuery(systemStatusQuery).data;
  const links = [
    { label: 'What’s new', href: status.changelogUrl },
    { label: 'Documentation', href: status.documentationUrl },
    { label: 'Source code', href: status.sourceCodeUrl },
  ];

  return (
    <footer className={clsx(styles.footer, className)}>
      <div className={styles.content}>
        <p className={styles.version}>Flowe {status.version}</p>
        <ul className={styles.links}>
          {links.map((link) => (
            <li key={link.label}>
              <a href={link.href} target="_blank" rel="noreferrer">
                {link.label}
              </a>
            </li>
          ))}
        </ul>
      </div>
    </footer>
  );
}
