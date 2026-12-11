// SPDX-License-Identifier: AGPL-3.0-or-later

import { defaultRangeExtractor, useVirtualizer, type Range } from '@tanstack/react-virtual';
import clsx from 'clsx';
import {
  memo,
  useEffect,
  useLayoutEffect,
  useRef,
  useState,
  type CSSProperties,
  type ReactNode,
} from 'react';
import type { BoardColumn, BoardTask } from './api';
import styles from './Board.module.css';
import { useColumnDrop } from './dnd/DragAndDrop';
import {
  columnElements,
  measureSlot,
  observeSlot,
  onSlotSizes,
  slotResizers,
  slotSize,
  useDragState,
} from './dnd/dragStore';
import { TaskCard } from './TaskCard';

/**
 * Columns with more cards than this mount only the visible ones (requirements §14.5): half the
 * shortest plain column that missed the frame target in the prototype's measurements (ADR 0039).
 */
export const virtualizationThreshold = 50;

/** The props of the cards in a column, apart from the cards themselves. */
export interface ColumnCardsProps {
  column: BoardColumn;
  /** The column's tasks, in manual order. */
  tasks: readonly BoardTask[];
  now: Date;
  /** Whether the user may move tasks (UpdateTask). */
  canMove: boolean;
  onOpenTask: (task: BoardTask) => void;
}

type DisplayItem =
  | { kind: 'card'; key: string; task: BoardTask; collapsed: boolean; position: number }
  | { kind: 'placeholder'; key: string };

/**
 * The column's cards as displayed: the dragged card's slot collapsed (it stays mounted, so dnd-kit
 * keeps its element) and a placeholder at the target index. ARIA positions describe the saved
 * order, so they don't change during a drag, and cards that don't move don't re-render (ADR 0039).
 */
function displayItems(
  tasks: readonly BoardTask[],
  sourceId: string | null,
  placeholderIndex: number,
): DisplayItem[] {
  const items: DisplayItem[] = [];
  let rest = 0;
  tasks.forEach((task, index) => {
    const collapsed = task.id === sourceId;
    if (!collapsed && rest === placeholderIndex) {
      items.push({ kind: 'placeholder', key: 'placeholder' });
    }
    items.push({ kind: 'card', key: task.id, task, collapsed, position: index + 1 });
    if (!collapsed) {
      rest++;
    }
  });
  if (placeholderIndex >= rest && placeholderIndex >= 0) {
    items.push({ kind: 'placeholder', key: 'placeholder' });
  }
  return items;
}

function useColumnDragState(columnId: string) {
  const sourceId = useDragState((state) =>
    state.drag?.sourceColumnId === columnId ? state.drag.taskId : null,
  );
  const placeholderIndex = useDragState((state) =>
    state.drag?.target.columnId === columnId ? state.drag.target.index : -1,
  );
  const placeholderSize = useDragState((state) =>
    state.drag?.target.columnId === columnId ? state.drag.slotSize : 0,
  );
  const highlightedId = useDragState((state) => state.highlightedTaskId);
  // Every column already renders again when a drag starts or ends, so this costs no renders.
  const isDragging = useDragState((state) => state.drag !== null);
  return { sourceId, placeholderIndex, placeholderSize, highlightedId, isDragging };
}

// memo: the React Compiler doesn't memoize elements created in a loop, so without it every card
// in a column would re-render whenever the column does, each time the target index changes.
const MemoTaskCard = memo(TaskCard);

/**
 * A column's cards, in a list that scrolls on its own (requirements §8.1). Every card is
 * positioned absolutely at an offset computed from the measured heights, and cards make room with
 * a CSS transition while a card is dragged. Long columns mount only the visible cards; otherwise
 * they work the same (ADR 0039).
 */
export function ColumnCards(props: ColumnCardsProps) {
  const { column } = props;
  // State, not a ref: the virtualizer needs the scroll container on a render after it mounts.
  const [scroller, setScroller] = useState<HTMLDivElement | null>(null);
  const list = useRef<HTMLDivElement | null>(null);
  const dropRef = useColumnDrop(column.id);

  useEffect(() => {
    const section = scroller?.closest<HTMLElement>('[data-column-id]');
    if (section && scroller && list.current) {
      columnElements.set(column.id, { column: section, scroller, list: list.current });
    }
    return () => {
      columnElements.delete(column.id);
    };
  }, [column.id, scroller]);

  const listRef = (element: HTMLDivElement | null) => {
    list.current = element;
    dropRef(element);
  };

  return (
    <div ref={setScroller} className={styles.cards}>
      {props.tasks.length > virtualizationThreshold ? (
        <VirtualCards {...props} listRef={listRef} scroller={scroller} />
      ) : (
        <PlainCards {...props} listRef={listRef} />
      )}
    </div>
  );
}

interface ListProps extends ColumnCardsProps {
  listRef: (element: HTMLDivElement | null) => void;
}

/** Every card mounted, at offsets computed from their measured heights. */
function PlainCards({ column, tasks, now, canMove, onOpenTask, listRef }: ListProps) {
  const { sourceId, placeholderIndex, placeholderSize, highlightedId, isDragging } =
    useColumnDragState(column.id);
  const items = displayItems(tasks, sourceId, placeholderIndex);
  const [, setLayoutVersion] = useState(0);

  // A card measured as it mounts, or one that changes height later, moves the cards below it.
  // Registered before the browser paints, so new cards never show at estimated offsets.
  useLayoutEffect(
    () =>
      onSlotSizes(column.id, () => {
        setLayoutVersion((version) => version + 1);
      }),
    [column.id],
  );

  const { starts, total } = stack(
    items.map((item) =>
      item.kind === 'placeholder' ? placeholderSize : item.collapsed ? 0 : slotSize(item.task.id),
    ),
  );

  return (
    <div
      ref={listRef}
      role="list"
      aria-label={`Tasks in ${column.name}`}
      className={styles.list}
      style={{ height: total }}
    >
      {lastPlaceholder(items.map((item, index) => ({ item, start: starts[index] ?? 0 }))).map(
        ({ item, start }) => (
          <Slot
            key={item.key}
            item={item}
            start={start}
            placeholderSize={placeholderSize}
            measure={measureSlot}
            columnId={column.id}
            setSize={tasks.length}
            isAnimated={isDragging}
          >
            {item.kind === 'card' && (
              <MemoTaskCard
                task={item.task}
                isInDoneColumn={column.isDone}
                now={now}
                canMove={canMove}
                isHighlighted={highlightedId === item.task.id}
                onOpen={onOpenTask}
              />
            )}
          </Slot>
        ),
      )}
    </div>
  );
}

/**
 * The slots in the order they are rendered: the placeholder last. Slots are placed by their
 * offsets, not by their order, so the placeholder's moving changes no element's place among its
 * siblings. Moving it among the cards would be a change to the list's children, after which
 * dnd-kit measures the dragged card again and re-renders every draggable on the board.
 */
function lastPlaceholder<T extends { item: DisplayItem }>(slots: readonly T[]): T[] {
  return [
    ...slots.filter((slot) => slot.item.kind === 'card'),
    ...slots.filter((slot) => slot.item.kind === 'placeholder'),
  ];
}

/** Where each slot starts when they are stacked, and their total height. */
function stack(sizes: readonly number[]): { starts: number[]; total: number } {
  const starts: number[] = [];
  let total = 0;
  for (const size of sizes) {
    starts.push(total);
    total += size;
  }
  return { starts, total };
}

/** Only the visible cards mounted, by TanStack Virtual, plus the dragged one wherever it is. */
function VirtualCards({
  column,
  tasks,
  now,
  canMove,
  onOpenTask,
  listRef,
  scroller,
}: ListProps & { scroller: HTMLDivElement | null }) {
  const { sourceId, placeholderIndex, placeholderSize, highlightedId, isDragging } =
    useColumnDragState(column.id);
  const items = displayItems(tasks, sourceId, placeholderIndex);
  const sourceIndex = items.findIndex((item) => item.kind === 'card' && item.collapsed);

  const virtualizer = useVirtualizer({
    count: items.length,
    getScrollElement: () => scroller,
    estimateSize: (index) => {
      const item = items[index];
      if (!item) {
        return 0;
      }
      if (item.kind === 'placeholder') {
        return placeholderSize;
      }
      return item.collapsed ? 0 : slotSize(item.task.id);
    },
    getItemKey: (index) => items[index]?.key ?? index,
    overscan: 6,
    rangeExtractor: (range: Range) => {
      // The dragged card stays mounted wherever the column scrolls: dnd-kit holds its element.
      const indexes = defaultRangeExtractor(range);
      if (sourceIndex >= 0 && !indexes.includes(sourceIndex)) {
        indexes.push(sourceIndex);
      }
      return indexes.sort((a, b) => a - b);
    },
  });

  useEffect(() => {
    // When an item changes size, the virtualizer shifts the scroll position by the difference if
    // the item lies entirely above the visible area, so that the content in view stays put. The
    // dragged card's collapsed slot counts as such when it is the column's first (zero high at
    // offset 0), and restoring it would scroll the column by a card's height. Collapsing and
    // restoring that slot never moves the content in view, so they are left out (ADR 0039).
    let ownResize = false;
    virtualizer.shouldAdjustScrollPositionOnItemSizeChange = (item, _delta, instance) =>
      !ownResize &&
      item.end <= (instance.scrollOffset ?? 0) &&
      instance.scrollDirection !== 'backward';
    slotResizers.set(column.id, (taskId, size) => {
      const index = virtualizer.measurementsCache.findIndex((item) => item.key === taskId);
      if (index < 0) {
        return;
      }
      ownResize = true;
      virtualizer.resizeItem(index, size);
      ownResize = false;
    });
    return () => {
      slotResizers.delete(column.id);
    };
  }, [column.id, virtualizer]);

  return (
    <div
      ref={listRef}
      role="list"
      aria-label={`Tasks in ${column.name}`}
      className={styles.list}
      style={{ height: virtualizer.getTotalSize() }}
    >
      {lastPlaceholder(
        virtualizer.getVirtualItems().flatMap((row) => {
          const item = items[row.index];
          return item ? [{ row, item }] : [];
        }),
      ).map(({ row, item }) => {
        return (
          <Slot
            key={row.key}
            item={item}
            start={row.start}
            index={row.index}
            placeholderSize={placeholderSize}
            measure={virtualizer.measureElement}
            columnId={column.id}
            setSize={tasks.length}
            isAnimated={isDragging}
          >
            {item.kind === 'card' && (
              <MemoTaskCard
                task={item.task}
                isInDoneColumn={column.isDone}
                now={now}
                canMove={canMove}
                isHighlighted={highlightedId === item.task.id}
                onOpen={onOpenTask}
              />
            )}
          </Slot>
        );
      })}
    </div>
  );
}

/**
 * A slot: a card plus the gap below it, so slot heights add up to card offsets exactly; or the
 * drop placeholder, as tall as the dragged card so nothing jumps on drop.
 */
function Slot({
  item,
  start,
  index,
  placeholderSize,
  measure,
  columnId,
  setSize,
  isAnimated,
  children,
}: {
  item: DisplayItem;
  start: number;
  /** The virtualizer's index of the slot, which it measures by. */
  index?: number;
  placeholderSize: number;
  /** Measures the slot as it mounts. It stays the same function, so a slot is measured once. */
  measure: (element: HTMLElement) => void;
  columnId: string;
  setSize: number;
  /**
   * Whether the slot glides to a new offset: only while a card is dragged, and never the dragged
   * card's own slot, which jumps to its new place under the overlay when the drop lands.
   */
  isAnimated: boolean;
  children: ReactNode;
}) {
  // Measured as it mounts, then observed while it is mounted.
  const slotRef = (element: HTMLDivElement | null) => {
    if (element === null) {
      return undefined;
    }
    measure(element);
    return observeSlot(element);
  };
  const style: CSSProperties = { transform: `translateY(${String(start)}px)` };
  if (item.kind === 'placeholder') {
    style.height = placeholderSize;
    return (
      <div
        ref={slotRef}
        data-index={index}
        aria-hidden="true"
        data-animated={isAnimated || undefined}
        className={clsx(styles.slot, styles.placeholderSlot)}
        style={style}
      >
        <div className={styles.placeholder}>Drop here</div>
      </div>
    );
  }
  return (
    <div
      ref={slotRef}
      role="listitem"
      aria-posinset={item.position}
      aria-setsize={setSize}
      aria-hidden={item.collapsed || undefined}
      data-index={index}
      data-slot-id={item.task.id}
      data-column-id={columnId}
      data-collapsed={item.collapsed || undefined}
      data-animated={(isAnimated && !item.collapsed) || undefined}
      className={clsx(styles.slot, item.collapsed && styles.collapsed)}
      style={style}
    >
      {children}
    </div>
  );
}
