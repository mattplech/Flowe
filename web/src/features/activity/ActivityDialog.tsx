// SPDX-License-Identifier: AGPL-3.0-or-later

import { useInfiniteQuery } from '@tanstack/react-query';
import { Link } from '@tanstack/react-router';
import { useVirtualizer } from '@tanstack/react-virtual';
import clsx from 'clsx';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { ApiError } from '../../shared/api';
import { useRegionalSettings } from '../../shared/lib';
import {
  Alert,
  Button,
  Dialog,
  FilterIcon,
  phoneQuery,
  Select,
  useMediaQuery,
} from '../../shared/ui';
import styles from './Activity.module.css';
import { activityQuery, type ActivityGroup, type ActivityPerson } from './api';
import { rowsOf } from './days';
import { EntryRow } from './EntryRow';
import { DateRangeFilter, DateRangeOptions } from './DateRangeFilter';
import {
  emptyExplanation,
  filtersSummary,
  groupLabels,
  hasFilters,
  noFilters,
  queryOf,
  type ActivityFilters,
} from './filters';

/** Older entries load once the list is this many rows from its end. */
const loadAhead = 15;

/**
 * The project's activity log (requirements §10.1), over the board at `?activity`: entries newest
 * first, grouped by day, with filters for the member, the group of actions and the date range,
 * which open in a sheet on phones. Older entries load while the list scrolls, and only the rows
 * near the view are rendered, so a long log stays fast. A task key opens the task while it exists.
 */
export function ActivityDialog({
  project,
  members,
  now,
  onClose,
}: {
  project: { key: string; name: string };
  /** The project's members, whom the member filter offers. */
  members: readonly ActivityPerson[];
  now: Date;
  onClose: () => void;
}) {
  const regional = useRegionalSettings();
  const isPhone = useMediaQuery(phoneQuery);
  const [filters, setFilters] = useState<ActivityFilters>(noFilters);
  const [sheetOpen, setSheetOpen] = useState(false);
  const query = useInfiniteQuery(activityQuery(project.key, queryOf(filters, regional.timeZone)));
  const entries = query.data?.pages.flatMap((page) => page.items) ?? [];
  const rows = rowsOf(entries, regional);
  const scrollRef = useRef<HTMLDivElement>(null);
  const memberName = members.find((member) => member.id === filters.userId)?.displayName;

  const virtualizer = useVirtualizer({
    count: rows.length,
    getScrollElement: () => scrollRef.current,
    estimateSize: (index) => (rows[index]?.kind === 'day' ? 43 : 50),
    getItemKey: (index) => rows[index]?.key ?? index,
    overscan: 8,
    // Before the list is measured: about the dialog's list, so the first page renders at once.
    initialRect: { width: 670, height: 700 },
  });
  const items = virtualizer.getVirtualItems();
  const lastIndex = items.at(-1)?.index ?? -1;
  const { hasNextPage, isFetchingNextPage, fetchNextPage } = query;
  useEffect(() => {
    if (hasNextPage && !isFetchingNextPage && lastIndex >= rows.length - loadAhead) {
      void fetchNextPage();
    }
  }, [hasNextPage, isFetchingNextPage, fetchNextPage, lastIndex, rows.length]);

  const changeFilters = (next: ActivityFilters) => {
    setFilters(next);
    if (scrollRef.current !== null) {
      scrollRef.current.scrollTop = 0;
    }
  };

  const memberOptions = [
    { id: 'all', label: 'All members' },
    ...[...members]
      .sort((left, right) => left.displayName.localeCompare(right.displayName))
      .map((member) => ({ id: member.id, label: member.displayName })),
  ];
  const groupOptions: { id: ActivityGroup | 'all'; label: string }[] = [
    { id: 'all', label: 'All actions' },
    ...Object.entries(groupLabels).map(([id, label]) => ({ id: id as ActivityGroup, label })),
  ];
  const memberSelect = (labelled: boolean) => (
    <Select
      {...(labelled ? { label: 'Member' } : { 'aria-label': 'Member' })}
      className={clsx(styles.filter)}
      options={memberOptions}
      value={filters.userId ?? 'all'}
      onChange={(id) => {
        changeFilters({ ...filters, userId: id === 'all' ? undefined : id });
      }}
    />
  );
  const groupSelect = (labelled: boolean) => (
    <Select
      {...(labelled ? { label: 'Action' } : { 'aria-label': 'Action' })}
      className={clsx(styles.filter)}
      options={groupOptions}
      value={filters.group ?? 'all'}
      onChange={(id) => {
        changeFilters({ ...filters, group: id === 'all' ? undefined : id });
      }}
    />
  );

  const taskLink = (taskKey: string, children: ReactNode) => (
    <Link
      to="/p/$key"
      params={{ key: project.key }}
      search={{ task: taskKey }}
      className={clsx(styles.taskLink)}
    >
      {children}
    </Link>
  );

  let content: ReactNode;
  if (query.isPending) {
    content = <p className={clsx(styles.status)}>Loading activity…</p>;
  } else if (query.isError && entries.length === 0) {
    content = (
      <div className={clsx(styles.empty)}>
        <Alert>
          {query.error instanceof ApiError
            ? query.error.message
            : 'Flowe can’t be reached. Check your connection and try again.'}
        </Alert>
        <Button variant="secondary" onPress={() => void query.refetch()}>
          Try again
        </Button>
      </div>
    );
  } else if (entries.length === 0) {
    content = hasFilters(filters) ? (
      <div className={clsx(styles.empty)}>
        <p className={clsx(styles.emptyTitle)}>No activity matches these filters.</p>
        <p className={clsx(styles.emptyText)}>{emptyExplanation(filters, memberName, regional)}</p>
        <Button
          variant="secondary"
          onPress={() => {
            changeFilters(noFilters);
          }}
        >
          Clear filters
        </Button>
      </div>
    ) : (
      <div className={clsx(styles.empty)}>
        <p className={clsx(styles.emptyTitle)}>No activity yet.</p>
      </div>
    );
  } else {
    content = (
      <>
        <div className={clsx(styles.rows)} style={{ height: virtualizer.getTotalSize() }}>
          {items.map((item) => {
            const row = rows[item.index];
            if (row === undefined) {
              return null;
            }
            return (
              <div
                key={item.key}
                ref={virtualizer.measureElement}
                data-index={item.index}
                className={clsx(styles.row)}
                style={{ transform: `translateY(${String(item.start)}px)` }}
              >
                {row.kind === 'day' ? (
                  <h3 className={clsx(styles.dayHeading)}>{row.heading}</h3>
                ) : (
                  <EntryRow entry={row.entry} now={now} taskLink={taskLink} />
                )}
              </div>
            );
          })}
        </div>
        {isFetchingNextPage && <p className={clsx(styles.loadingMore)}>Loading older entries…</p>}
        {query.isError && !isFetchingNextPage && (
          <div className={clsx(styles.loadingMore)}>
            <Button variant="quiet" onPress={() => void fetchNextPage()}>
              Older entries couldn’t be loaded. Try again
            </Button>
          </div>
        )}
      </>
    );
  }

  return (
    <Dialog
      title="Activity"
      subtitle={
        <>
          <bdi>{project.name}</bdi> · {project.key}
        </>
      }
      isOpen
      onClose={onClose}
      className={clsx(styles.dialog)}
    >
      <div className={clsx(styles.layout)}>
        {isPhone ? (
          <div className={clsx(styles.phoneFilters)}>
            <Button
              variant="secondary"
              onPress={() => {
                setSheetOpen(true);
              }}
            >
              <FilterIcon size={16} aria-hidden />
              Filters
            </Button>
            <span className={clsx(styles.summary)}>
              {filtersSummary(filters, memberName, regional)}
            </span>
          </div>
        ) : (
          <div className={clsx(styles.filters)} role="group" aria-label="Filters">
            {memberSelect(false)}
            {groupSelect(false)}
            <DateRangeFilter
              range={filters.range}
              onChange={(range) => {
                changeFilters({ ...filters, range });
              }}
            />
          </div>
        )}
        <div ref={scrollRef} className={clsx(styles.scroller)} aria-busy={query.isFetching}>
          {content}
        </div>
      </div>
      {isPhone && (
        <Dialog
          title="Filters"
          isOpen={sheetOpen}
          phoneSheet="bottom"
          onClose={() => {
            setSheetOpen(false);
          }}
          footer={
            <Button
              variant="secondary"
              onPress={() => {
                changeFilters(noFilters);
              }}
            >
              Clear filters
            </Button>
          }
        >
          {memberSelect(true)}
          {groupSelect(true)}
          <DateRangeOptions
            showLabel
            range={filters.range}
            onChange={(range) => {
              changeFilters({ ...filters, range });
            }}
          />
        </Dialog>
      )}
    </Dialog>
  );
}
