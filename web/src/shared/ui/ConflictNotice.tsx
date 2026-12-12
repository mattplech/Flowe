// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { accentClass, accentLabel, type AccentName } from './accent';
import { Alert } from './Alert';
import { Button } from './Button';
import styles from './ConflictNotice.module.css';

/** A field someone else changed, with its value as it is now. */
export interface ConflictChange {
  /** The field's name, such as "Title". */
  label: string;
  /** The new value; with `details`, the line that shows or hides them, such as "Show". */
  value: ReactNode;
  /** A long new value, such as a description, which starts hidden. */
  details?: ReactNode;
}

/**
 * Says that someone else changed an item since the user loaded it, lists the fields that differ
 * now, and lets the user choose (requirements §9.1): Reload, which shows the other change and drops
 * the user's, or Overwrite, which saves the user's changes over it. Until then the user's edits
 * stay where they are, so they are never replaced silently.
 */
export function ConflictNotice({
  subject,
  changes,
  onReload,
  onOverwrite,
  isPending = false,
  onDismiss,
  className,
}: {
  /** What was changed, such as "this task". */
  subject: string;
  changes: readonly ConflictChange[];
  onReload: () => void;
  onOverwrite: () => void;
  /** While Overwrite is being saved. */
  isPending?: boolean;
  /** Closes the notice without choosing, where the edit isn't kept anyway, as on the board. */
  onDismiss?: (() => void) | undefined;
  className?: string | undefined;
}) {
  return (
    <Alert className={clsx(styles.conflict, className)}>
      <p className={clsx(styles.message)}>
        Someone else changed {subject} in the meantime.
        {changes.length > 0 && ' It now has:'}
      </p>
      {changes.length > 0 && (
        <dl className={clsx(styles.changes)}>
          {changes.map((change) => (
            <div key={change.label} className={clsx(styles.change)}>
              <dt className={clsx(styles.label)}>{change.label}</dt>
              <dd className={clsx(styles.value)}>
                {change.details === undefined ? (
                  change.value
                ) : (
                  <details className={clsx(styles.details)}>
                    <summary className={clsx(styles.summary)}>{change.value}</summary>
                    <div className={clsx(styles.detailsBody)}>{change.details}</div>
                  </details>
                )}
              </dd>
            </div>
          ))}
        </dl>
      )}
      <p className={clsx(styles.hint)}>
        Reload shows their version and drops your changes. Overwrite saves yours over theirs.
      </p>
      <div className={clsx(styles.buttons)}>
        <Button variant="secondary" isDisabled={isPending} onPress={onReload}>
          Reload
        </Button>
        <Button variant="secondary" isDisabled={isPending} onPress={onOverwrite}>
          Overwrite
        </Button>
        {onDismiss !== undefined && (
          <Button variant="quiet" onPress={onDismiss}>
            Dismiss
          </Button>
        )}
      </div>
    </Alert>
  );
}

/** A color of the palette as a value in a {@link ConflictNotice}: a dot and its name. */
export function ConflictColor({ color }: { color: AccentName }) {
  return (
    <span className={clsx(styles.color)}>
      <span className={clsx(styles.dot, accentClass(color))} aria-hidden />
      {accentLabel(color)}
    </span>
  );
}
