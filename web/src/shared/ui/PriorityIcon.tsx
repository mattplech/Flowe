// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { PriorityName } from '../tokens/tokens';
import styles from './PriorityIcon.module.css';

/** The level names as people read them (requirements §8.3). */
export const priorityLabels: Record<PriorityName, string> = {
  low: 'Low',
  normal: 'Normal',
  high: 'High',
  critical: 'Critical',
};

const bars: Record<Exclude<PriorityName, 'critical'>, number> = { low: 1, normal: 2, high: 3 };

/**
 * A task's priority (requirements §8.3), from the priority palette: signal bars whose number and
 * color differ per level, and a red badge with "!" for Critical. The level's name is its tooltip
 * and accessible name, so color is never the only signal.
 */
export function PriorityIcon({
  priority,
  className,
}: {
  priority: PriorityName;
  className?: string | undefined;
}) {
  const label = `${priorityLabels[priority]} priority`;
  return (
    <svg
      role="img"
      aria-label={label}
      viewBox="0 0 14 14"
      width="14"
      height="14"
      className={clsx(styles.icon, styles[priority], className)}
    >
      <title>{label}</title>
      {priority === 'critical' ? (
        <>
          <rect x="0.5" y="0.5" width="13" height="13" rx="3" className={styles.badge} />
          <rect x="6.1" y="3" width="1.8" height="5" rx="0.9" className={styles.mark} />
          <circle cx="7" cy="10.4" r="1.05" className={styles.mark} />
        </>
      ) : (
        [
          { x: 1.5, y: 8.5, height: 4 },
          { x: 5.5, y: 5, height: 7.5 },
          { x: 9.5, y: 1.5, height: 11 },
        ].map((bar, index) => (
          <rect
            key={bar.x}
            x={bar.x}
            y={bar.y}
            width="3"
            height={bar.height}
            rx="1"
            className={index < bars[priority] ? styles.filled : styles.empty}
          />
        ))
      )}
    </svg>
  );
}
