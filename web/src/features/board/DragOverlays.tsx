// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { motion, useSpring } from 'motion/react';
import { usePrefersReducedMotion } from '../../shared/lib';
import { accentClass, CircleCheckIcon, VisuallyHidden } from '../../shared/ui';
import type { BoardColumn, BoardTask } from './api';
import styles from './Board.module.css';
import { overlayTilt, overlayX, overlayY, useDragState } from './dnd/dragStore';
import { DraggedTaskCard } from './TaskCard';

/**
 * The card being dragged (requirements §8.5). Its horizontal speed over the board turns into a
 * tilt around the point where it was grabbed, capped at ±10° (dnd/dragController.ts), and a spring
 * follows it, so the card swings while it moves and settles upright when it stops. With reduced
 * motion it doesn't swing.
 */
export function CardOverlay({ tasks, now }: { tasks: ReadonlyMap<string, BoardTask>; now: Date }) {
  const overlay = useDragState((state) => state.overlay);
  const rotate = useSpring(overlayTilt, { stiffness: 260, damping: 18, mass: 0.6 });
  const reducedMotion = usePrefersReducedMotion();
  const task = overlay ? tasks.get(overlay.taskId) : undefined;
  if (!overlay || !task) {
    return null;
  }
  return (
    <motion.div
      className={styles.overlay}
      aria-hidden="true"
      style={{
        x: overlayX,
        y: overlayY,
        rotate: reducedMotion ? 0 : rotate,
        width: overlay.width,
        transformOrigin: `${String(overlay.pivotX)}px ${String(overlay.pivotY)}px`,
      }}
    >
      <DraggedTaskCard task={task} isInDoneColumn={overlay.isInDoneColumn} now={now} />
    </motion.div>
  );
}

/** A column dragged by its header: a copy of the header follows the pointer (requirements §8.2). */
export function ColumnOverlay({ columns }: { columns: readonly BoardColumn[] }) {
  const columnDrag = useDragState((state) => state.columnDrag);
  const column = columns.find((candidate) => candidate.id === columnDrag?.columnId);
  if (!columnDrag || !column) {
    return null;
  }
  return (
    <motion.div
      className={styles.overlay}
      aria-hidden="true"
      style={{ x: overlayX, y: overlayY, width: columnDrag.width }}
    >
      <div className={clsx(styles.columnHeader, styles.columnOverlay)}>
        {column.isDone ? (
          <CircleCheckIcon size={16} className={styles.doneIcon} aria-hidden />
        ) : (
          <span className={clsx(styles.dot, accentClass(column.color))} aria-hidden />
        )}
        <span className={styles.columnName}>
          <bdi>{column.name}</bdi>
        </span>
        <span className={styles.count}>{column.taskCount}</span>
      </div>
    </motion.div>
  );
}

/** Where a column dragged by its header would land, in the gap between two columns. */
export function ColumnMarker() {
  const left = useDragState((state) => state.columnDrag?.markerLeft ?? null);
  return left === null ? null : (
    <span className={styles.columnMarker} style={{ left }} aria-hidden="true" />
  );
}

/** Reads the board's own announcements of drag positions to screen readers (requirements §13.6). */
export function DragAnnouncer() {
  const announcement = useDragState((state) => state.announcement);
  return (
    <div aria-live="assertive" aria-atomic="true">
      <VisuallyHidden>{announcement}</VisuallyHidden>
    </div>
  );
}
