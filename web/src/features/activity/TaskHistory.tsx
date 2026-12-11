// SPDX-License-Identifier: AGPL-3.0-or-later

import { useInfiniteQuery, useQueryClient } from '@tanstack/react-query';
import clsx from 'clsx';
import { useEffect, useRef, type UIEvent } from 'react';
import { Button } from '../../shared/ui';
import styles from './Activity.module.css';
import { taskHistoryQuery } from './api';
import { EntryRow } from './EntryRow';

/** Older entries load once the list is scrolled this close to its end, in pixels. */
const loadAhead = 120;

/**
 * A task's history in the task detail dialog (requirements §8.3, §10.1), for users with
 * ViewActivityLog: its entries, newest first, in a list with a maximum height that scrolls on its
 * own, under a heading that says how many it holds. Older entries load while it scrolls. It loads
 * again whenever the task changes, given by `changedAt`.
 */
export function TaskHistory({
  taskKey,
  changedAt,
  now,
}: {
  taskKey: string;
  /** The task's "Updated at": a change made in the dialog adds to its history. */
  changedAt: string;
  now: Date;
}) {
  const queryClient = useQueryClient();
  const options = taskHistoryQuery(taskKey);
  const query = useInfiniteQuery(options);
  const seenChange = useRef(changedAt);
  useEffect(() => {
    if (seenChange.current !== changedAt) {
      seenChange.current = changedAt;
      void queryClient.invalidateQueries({ queryKey: options.queryKey });
    }
  }, [changedAt, queryClient, options.queryKey]);

  const entries = query.data?.pages.flatMap((page) => page.items) ?? [];
  const totalCount = query.data?.pages[0]?.totalCount;
  const loadMore = (event: UIEvent<HTMLElement>) => {
    const list = event.currentTarget;
    if (
      query.hasNextPage &&
      !query.isFetchingNextPage &&
      list.scrollTop + list.clientHeight >= list.scrollHeight - loadAhead
    ) {
      void query.fetchNextPage();
    }
  };

  return (
    <section className={clsx(styles.history)} aria-labelledby="task-history">
      <h3 id="task-history" className={clsx(styles.historyHeading)}>
        History
        {totalCount !== undefined && (
          <span className={clsx(styles.historyCount)}> · {totalCount}</span>
        )}
      </h3>
      {query.isPending ? (
        <p className={clsx(styles.historyStatus)}>Loading history…</p>
      ) : query.isError && entries.length === 0 ? (
        <p className={clsx(styles.historyStatus)}>
          The history couldn’t be loaded.{' '}
          <Button variant="quiet" onPress={() => void query.refetch()}>
            Try again
          </Button>
        </p>
      ) : entries.length === 0 ? (
        <p className={clsx(styles.historyStatus)}>No history yet.</p>
      ) : (
        <ol className={clsx(styles.historyList)} onScroll={loadMore} aria-label="History">
          {entries.map((entry) => (
            <li key={entry.id}>
              <EntryRow entry={entry} now={now} inTask />
            </li>
          ))}
          {query.isFetchingNextPage && (
            <li className={clsx(styles.historyStatus)}>Loading older entries…</li>
          )}
        </ol>
      )}
    </section>
  );
}
