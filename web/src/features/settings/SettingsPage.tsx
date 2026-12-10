// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link } from '@tanstack/react-router';
import type { ReactNode } from 'react';
import { ClockIcon, PaletteIcon, UserIcon } from '../../shared/ui';
import styles from './SettingsPage.module.css';

const sections = [
  { to: '/settings/profile', label: 'Profile', Icon: UserIcon },
  { to: '/settings/appearance', label: 'Appearance', Icon: PaletteIcon },
  { to: '/settings/regional', label: 'Regional', Icon: ClockIcon },
] as const;

/**
 * The settings page (requirements §13.3): its title, its sections on the left, or on phones as a
 * row of tabs above them, and the open section. Step 4 of the delivery plan has Profile, Appearance
 * and Regional; Security, Access tokens and Account join them with the features they hold.
 */
export function SettingsPage({ children }: { children: ReactNode }) {
  return (
    <div className={styles.page}>
      <h1 className={styles.title}>Settings</h1>
      <div className={styles.layout}>
        <nav aria-label="Settings" className={styles.nav}>
          {sections.map(({ to, label, Icon }) => (
            <Link
              key={to}
              to={to}
              className={styles.navItem}
              activeProps={{ 'aria-current': 'page' }}
            >
              <Icon size={16} className={styles.navIcon} />
              {label}
            </Link>
          ))}
        </nav>
        <div className={styles.section}>{children}</div>
      </div>
    </div>
  );
}

/** A section's heading and the sentence under it. */
export function SectionHeading({ title, description }: { title: string; description: string }) {
  return (
    <div className={styles.heading}>
      <h2 className={styles.sectionTitle}>{title}</h2>
      <p className={styles.description}>{description}</p>
    </div>
  );
}

/** A card of related settings, named by its heading. */
export function SettingsCard({
  title,
  description,
  children,
}: {
  title: string;
  description?: string;
  children: ReactNode;
}) {
  return (
    <section className={styles.card} aria-label={title}>
      <div className={styles.cardHeading}>
        <h3 className={styles.cardTitle}>{title}</h3>
        {description !== undefined && <p className={styles.description}>{description}</p>}
      </div>
      {children}
    </section>
  );
}
