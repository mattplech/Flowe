// SPDX-License-Identifier: AGPL-3.0-or-later

import { Link, useRouter } from '@tanstack/react-router';
import { ApiError } from '../../shared/api';
import { Button } from '../../shared/ui';
import styles from './BoardErrorPage.module.css';

/**
 * Shown when a board can't be opened. A project that doesn't exist and one the user can't view
 * look the same (requirements §11).
 */
export function BoardErrorPage({ error }: { error: unknown }) {
  const router = useRouter();
  const notFound = error instanceof ApiError && error.code === 'project.not_found';
  return (
    <div className={styles.page}>
      <h1 className={styles.title}>
        {notFound ? 'Project not found' : 'The board couldn’t be opened'}
      </h1>
      <p className={styles.text}>
        {notFound
          ? 'There is no project with this key, or you aren’t a member of it.'
          : error instanceof ApiError
            ? error.message
            : 'Flowe can’t be reached. Check your connection and try again.'}
      </p>
      <div className={styles.actions}>
        {!notFound && <Button onPress={() => void router.invalidate()}>Try again</Button>}
        <Link to="/" className={styles.home}>
          Back to all projects
        </Link>
      </div>
    </div>
  );
}
